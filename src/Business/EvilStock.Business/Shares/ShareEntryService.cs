using EvilBrains.EvilStock.Api.Contract.Shares;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Shares;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Shares;

internal sealed class ShareEntryService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    IPriceDownloadSignal priceDownloads,
    TimeProvider clock) : IShareEntryService
{
    // A sale's fee and withdrawal carry the sale's id with these suffixes.
    private const string FeeSuffix = ":fee";

    private const string WithdrawalSuffix = ":withdrawal";

    public async Task<ShareEntriesResult> ListShareEntries(Guid accountId, CancellationToken token)
    {
        var found = await this.FindAccount(accountId, token);

        if (found is not ShareAccount account)
            return (ShareEntryFailure)found.Value;

        var transactions = await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId)
            .Select(static transaction => new StoredTransaction(
                transaction.Id,
                transaction.Day,
                transaction.Kind,
                transaction.DedupeKey,
                transaction.Created,
                transaction.Entries
                    .Select(static entry => new StoredEntry(entry.Asset!.Kind, entry.Quantity))
                    .ToList()))
            .ToListAsync(token);

        var fees = transactions
            .Where(static transaction => transaction.Kind == TransactionKind.Fee && transaction.DedupeKey is not null)
            .ToDictionary(static transaction => transaction.DedupeKey!, static transaction => -transaction.Entries.Sum(static entry => entry.Quantity), StringComparer.Ordinal);

        var entries = transactions
            .Where(static transaction => transaction.Kind is TransactionKind.Vesting or TransactionKind.Sell)
            .OrderByDescending(static transaction => transaction.Day)
            .ThenByDescending(static transaction => transaction.Created)
            .ThenByDescending(static transaction => transaction.Id)
            .Select(transaction => Item(transaction, fees))
            .ToList();

        var held = transactions.Sum(static transaction => transaction.Entries.Where(static entry => entry.Kind == AssetKind.Stock).Sum(static entry => entry.Quantity));
        var price = await this.LastClose(account.AssetId, PragueCalendar.Today(clock), token);
        var rate = price is null || account.QuoteAssetId == Asset.CzkId ? 1 : (await this.LastClose(account.QuoteAssetId, price.Day, token))?.Close;

        return new ShareEntriesItem
        {
            Held = held,
            Entries = entries,
            Price = price?.Close,
            PriceDay = price?.Day,
            Rate = price is null ? null : rate,
            Value = price is null || rate is null ? null : held * price.Close * rate,
        };
    }

    public async Task<ShareEntryResult> AddVesting(Guid accountId, ShareVestingCreate request, CancellationToken token)
    {
        var found = await this.FindAccount(accountId, token);

        if (found is not ShareAccount account)
            return (ShareEntryFailure)found.Value;

        if (this.DayFailure(request.Day) is { } invalid)
            return invalid;

        return await this.Write(
            account,
            portfolioId =>
            [
                new Transaction
                {
                    Id = Guid.CreateVersion7(),
                    PortfolioId = portfolioId,
                    Day = request.Day,
                    Kind = TransactionKind.Vesting,
                    Entries = [new Entry { AssetId = account.AssetId, Quantity = request.Quantity }],
                },
            ],
            static vesting => Item(vesting.Id, vesting.Day, ShareEntryKind.Vesting, quantity: vesting.Entries.Single().Quantity, pricePerShare: null, fee: null),
            static shortfall => $"Po tomto přidělení by prodej z {Day(shortfall.Day)} neměl dost kusů.",
            token);
    }

    public async Task<ShareEntryResult> AddSale(Guid accountId, ShareSaleCreate request, CancellationToken token)
    {
        var found = await this.FindAccount(accountId, token);

        if (found is not ShareAccount account)
            return (ShareEntryFailure)found.Value;

        if (this.DayFailure(request.Day) is { } invalid)
            return invalid;

        if (PrecisionFailure(request) is { } imprecise)
            return imprecise;

        var proceeds = request.Quantity * request.PricePerShare;

        if (request.Fee >= proceeds)
            return ShareEntryFailure.FeeNotBelowProceeds;

        return await this.Write(
            account,
            portfolioId =>
            {
                var saleId = Guid.CreateVersion7();
                var sale = new Transaction
                {
                    Id = saleId,
                    PortfolioId = portfolioId,
                    Day = request.Day,
                    Kind = TransactionKind.Sell,
                    Entries = [new Entry { AssetId = account.AssetId, Quantity = -request.Quantity }, new Entry { AssetId = account.QuoteAssetId, Quantity = proceeds }],
                };
                var withdrawal = new Transaction
                {
                    PortfolioId = portfolioId,
                    Day = request.Day,
                    Kind = TransactionKind.Withdrawal,
                    DedupeKey = saleId + WithdrawalSuffix,
                    Entries = [new Entry { AssetId = account.QuoteAssetId, Quantity = -(proceeds - request.Fee) }],
                };

                if (request.Fee == 0)
                    return [sale, withdrawal];

                var fee = new Transaction
                {
                    PortfolioId = portfolioId,
                    Day = request.Day,
                    Kind = TransactionKind.Fee,
                    DedupeKey = saleId + FeeSuffix,
                    Entries = [new Entry { AssetId = account.QuoteAssetId, Quantity = -request.Fee }],
                };

                return [sale, fee, withdrawal];
            },
            sale => Item(sale.Id, sale.Day, ShareEntryKind.Sale, request.Quantity, request.PricePerShare, request.Fee),
            shortfall => SaleReason(request, shortfall),
            token);
    }

    public async Task<ShareEntryRefusal?> DeleteShareEntry(Guid accountId, Guid entryId, CancellationToken token)
    {
        var found = await this.FindAccount(accountId, token);

        if (found is ShareEntryFailure failure)
            return failure;

        var account = (ShareAccount)found.Value;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);
        await locks.AcquireForTransaction(LockName.ShareEntry, token);

        var entry = await dbContext.Transactions
            .Where(stored => stored.Id == entryId
                && stored.Portfolio!.AccountId == accountId
                && (stored.Kind == TransactionKind.Vesting || stored.Kind == TransactionKind.Sell))
            .Select(static stored => new DeletedEntry(stored.Id, stored.PortfolioId, stored.Day))
            .SingleOrDefaultAsync(token);

        if (entry is null)
            return ShareEntryFailure.EntryNotFound;

        var before = await ShareSplits.ListChanges(dbContext, entry.PortfolioId, account.AssetId, token);

        string[] parts = [entry.EntryId + FeeSuffix, entry.EntryId + WithdrawalSuffix];

        await dbContext.Transactions
            .Where(stored => stored.Id == entry.EntryId || (stored.PortfolioId == entry.PortfolioId && parts.Contains(stored.DedupeKey)))
            .ExecuteDeleteAsync(token);

        var after = await ShareSplits.ListChanges(dbContext, entry.PortfolioId, account.AssetId, token);

        // Only a vesting adds shares, so only its delete can leave a later sale short.
        if (ShareHoldings.NewShortfall(before, after) is { } shortfall)
            return new ShareEntryRejection($"Bez přidělení z {Day(entry.Day)} by prodej z {Day(shortfall.Day)} neměl dost kusů.");

        await ShareSplits.Book(dbContext, entry.PortfolioId, account.AssetId, clock.GetUtcNow().UtcDateTime, token);

        await dbContext.Portfolios
            .Where(portfolio => portfolio.Id == entry.PortfolioId && !dbContext.Transactions.Any(other => other.PortfolioId == portfolio.Id))
            .ExecuteDeleteAsync(token);

        await transaction.CommitAsync(token);

        return null;
    }

    /// <summary>
    /// Adds the transactions of one entry to the account's portfolio, creating it with the first entry;
    /// the first transaction is the entry.
    /// </summary>
    private async Task<ShareEntryResult> Write(
        ShareAccount account,
        Func<Guid, IReadOnlyList<Transaction>> plan,
        Func<Transaction, ShareEntryItem> answer,
        Func<ShareShortfall, string> reason,
        CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);
        await locks.AcquireForTransaction(LockName.ShareEntry, token);

        // A delete of the account may have finished while the entry waited.
        if (!await dbContext.Accounts.AnyAsync(stored => stored.Id == account.AccountId, token))
            return ShareEntryFailure.AccountNotFound;

        var portfolioId = await this.ResolvePortfolio(account, token);
        var before = await ShareSplits.ListChanges(dbContext, portfolioId, account.AssetId, token);
        var planned = plan(portfolioId);

        dbContext.Transactions.AddRange(planned);
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        var changes = await ShareSplits.ListChanges(dbContext, portfolioId, account.AssetId, token);

        if (ShareHoldings.NewShortfall(before, changes) is { } shortfall)
            return new ShareEntryRejection(reason(shortfall));

        await ShareSplits.Book(dbContext, portfolioId, account.AssetId, clock.GetUtcNow().UtcDateTime, token);

        // A split may have pushed the holding over the limit; only an entry that raises it is refused.
        var held = changes.Sum(static change => change.Quantity);

        if (held > ShareLimits.MaxQuantity && held > before.Sum(static change => change.Quantity))
            return ShareEntryFailure.HoldingAboveLimit;

        await transaction.CommitAsync(token);
        await this.AnnounceNewTransactions(planned);

        return answer(planned[0]);
    }

    /// <summary>
    /// Stamps the transactions with the end of the commit and wakes the price download; one that listed its assets
    /// before is not taken for one that saw them. A request cancelled after the commit still does both.
    /// </summary>
    private async Task AnnounceNewTransactions(IReadOnlyList<Transaction> planned)
    {
        var transactionIds = planned.Select(static transaction => transaction.Id).ToList();

        await dbContext.Transactions
            .Where(transaction => transactionIds.Contains(transaction.Id))
            .ExecuteUpdateAsync(setters => setters.SetProperty(static transaction => transaction.Created, clock.GetUtcNow().UtcDateTime), CancellationToken.None);

        priceDownloads.Request(userId: null);
    }

    /// <summary>
    /// The employee shares account with its stock, or why there is none.
    /// </summary>
    private async Task<ShareAccountLookup> FindAccount(Guid accountId, CancellationToken token)
    {
        var account = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .Select(static account => new
            {
                account.Platform,
                Share = account.ShareAsset == null ? null : new ShareAccount(account.Id, account.ShareAsset.Id, account.ShareAsset.PriceSymbol!, account.ShareAsset.QuoteAssetId!.Value),
            })
            .SingleOrDefaultAsync(token);

        if (account is null)
            return ShareEntryFailure.AccountNotFound;

        return account is { Platform: Platform.EmployeeShares, Share: { } share } ? share : ShareEntryFailure.NotEmployeeSharesAccount;
    }

    /// <summary>
    /// The last stored close of an asset on or before a day.
    /// </summary>
    private async Task<DayClose?> LastClose(Guid assetId, DateOnly day, CancellationToken token)
    {
        return await dbContext.Prices
            .Where(price => price.AssetId == assetId && price.Day <= day)
            .OrderByDescending(static price => price.Day)
            .Select(static price => new DayClose(price.Day, price.Close))
            .FirstOrDefaultAsync(token);
    }

    private ShareEntryFailure? DayFailure(DateOnly day)
    {
        return day < InvestmentSelection.FirstDay || day > PragueCalendar.Today(clock) ? ShareEntryFailure.DayOutOfRange : null;
    }

    private static ShareEntryFailure? PrecisionFailure(ShareSaleCreate request)
    {
        if (TooPrecise(request.Quantity))
            return ShareEntryFailure.QuantityTooPrecise;

        if (TooPrecise(request.PricePerShare))
            return ShareEntryFailure.PriceTooPrecise;

        return TooPrecise(request.Fee) ? ShareEntryFailure.FeeTooPrecise : null;

        static bool TooPrecise(decimal value)
        {
            return decimal.Round(value, ShareLimits.MaxDecimals, MidpointRounding.ToZero) != value;
        }
    }

    /// <summary>
    /// The account's one portfolio carries the stock's symbol.
    /// </summary>
    private async Task<Guid> ResolvePortfolio(ShareAccount account, CancellationToken token)
    {
        var portfolioId = await dbContext.Portfolios
            .Where(portfolio => portfolio.AccountId == account.AccountId)
            .Select(static portfolio => (Guid?)portfolio.Id)
            .SingleOrDefaultAsync(token);

        if (portfolioId is { } existing)
            return existing;

        var portfolio = new Portfolio { Id = Guid.CreateVersion7(), AccountId = account.AccountId, Name = account.Symbol };

        dbContext.Portfolios.Add(portfolio);

        return portfolio.Id;
    }

    /// <summary>
    /// Why a sale is refused: it sells more than its day holds, or it leaves a later sale short.
    /// </summary>
    private static string SaleReason(ShareSaleCreate request, ShareShortfall shortfall)
    {
        if (shortfall.Day != request.Day)
            return $"Po tomto prodeji by prodej z {Day(shortfall.Day)} neměl dost kusů.";

        var held = Math.Max(shortfall.Held + request.Quantity, 0);

        return $"K {Day(request.Day)} je v držení {Pieces(held)} ks, prodat {Pieces(request.Quantity)} ks nejde.";
    }

    private static string Pieces(decimal quantity)
    {
        return quantity.ToString("0.######", CultureInfo.InvariantCulture).Replace('.', ',');
    }

    private static string Day(DateOnly day)
    {
        return day.ToString("d. M. yyyy", CultureInfo.InvariantCulture);
    }

    private static ShareEntryItem Item(StoredTransaction transaction, Dictionary<string, decimal> fees)
    {
        var shares = transaction.Entries.Where(static entry => entry.Kind == AssetKind.Stock).Sum(static entry => entry.Quantity);

        if (transaction.Kind == TransactionKind.Vesting)
            return Item(transaction.Id, transaction.Day, ShareEntryKind.Vesting, shares, pricePerShare: null, fee: null);

        var proceeds = transaction.Entries.Where(static entry => entry.Kind == AssetKind.Currency).Sum(static entry => entry.Quantity);

        return Item(transaction.Id, transaction.Day, ShareEntryKind.Sale, -shares, proceeds / -shares, fees.GetValueOrDefault(transaction.Id + FeeSuffix));
    }

    private static ShareEntryItem Item(Guid entryId, DateOnly day, ShareEntryKind kind, decimal quantity, decimal? pricePerShare, decimal? fee)
    {
        return new ShareEntryItem { Id = entryId, Day = day, Kind = kind, Quantity = quantity, PricePerShare = pricePerShare, Fee = fee };
    }

    /// <summary>
    /// An employee shares account, its stock's asset, Yahoo symbol and quote currency.
    /// </summary>
    private sealed record ShareAccount(Guid AccountId, Guid AssetId, string Symbol, Guid QuoteAssetId);

    private readonly union ShareAccountLookup(ShareAccount, ShareEntryFailure);

    private sealed record StoredTransaction(Guid Id, DateOnly Day, TransactionKind Kind, string? DedupeKey, DateTime Created, List<StoredEntry> Entries);

    private sealed record StoredEntry(AssetKind Kind, decimal Quantity);

    /// <summary>
    /// An entry to delete, its portfolio and its day.
    /// </summary>
    private sealed record DeletedEntry(Guid EntryId, Guid PortfolioId, DateOnly Day);
}
