using EvilBrains.EvilStock.Api.Contract.Shares;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Shares;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Shares;

internal sealed class ShareEntryService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    PriceDownloadSignal priceDownloads,
    TimeProvider clock,
    ILogger<ShareEntryService> logger) : IShareEntryService
{
    /// <summary>
    /// The symbol of the shares, of their asset at Yahoo and of the account's one portfolio.
    /// </summary>
    public const string Symbol = "SMWB";

    // A sale's fee and withdrawal carry the sale's id with these suffixes.
    private const string FeeSuffix = ":fee";

    private const string WithdrawalSuffix = ":withdrawal";

    public async Task<ShareEntriesResult> ListShareEntries(Guid accountId, CancellationToken token)
    {
        if (await this.AccountFailure(accountId, token) is { } failure)
            return failure;

        var transactions = await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId && transaction.Portfolio.Name == Symbol)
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

        return new ShareEntriesItem
        {
            Held = (int)transactions.Sum(static transaction => transaction.Entries.Where(static entry => entry.Kind == AssetKind.Stock).Sum(static entry => entry.Quantity)),
            Entries = entries,
        };
    }

    public async Task<ShareEntryResult> AddVesting(Guid accountId, ShareVestingCreate request, CancellationToken token)
    {
        if (await this.AccountFailure(accountId, token) is { } failure)
            return failure;

        if (this.DayFailure(request.Day) is { } invalid)
            return invalid;

        return await this.Write(
            accountId,
            (portfolioId, assetId) =>
            [
                new Transaction
                {
                    Id = Guid.CreateVersion7(),
                    PortfolioId = portfolioId,
                    Day = request.Day,
                    Kind = TransactionKind.Vesting,
                    Entries = [new Entry { AssetId = assetId, Quantity = request.Quantity }],
                },
            ],
            static vesting => Item(vesting.Id, vesting.Day, ShareEntryKind.Vesting, quantity: (int)vesting.Entries.Single().Quantity, pricePerShare: null, fee: null),
            token);
    }

    public async Task<ShareEntryResult> AddSale(Guid accountId, ShareSaleCreate request, CancellationToken token)
    {
        if (await this.AccountFailure(accountId, token) is { } failure)
            return failure;

        if (this.DayFailure(request.Day) is { } invalid)
            return invalid;

        if (decimal.Round(request.PricePerShare, ShareLimits.MaxDecimals, MidpointRounding.ToZero) != request.PricePerShare)
            return ShareEntryFailure.PriceTooPrecise;

        if (decimal.Round(request.Fee, ShareLimits.MaxDecimals, MidpointRounding.ToZero) != request.Fee)
            return ShareEntryFailure.FeeTooPrecise;

        var proceeds = request.Quantity * request.PricePerShare;

        if (request.Fee >= proceeds)
            return ShareEntryFailure.FeeNotBelowProceeds;

        return await this.Write(
            accountId,
            (portfolioId, assetId) =>
            {
                var saleId = Guid.CreateVersion7();
                var sale = new Transaction
                {
                    Id = saleId,
                    PortfolioId = portfolioId,
                    Day = request.Day,
                    Kind = TransactionKind.Sell,
                    Entries = [new Entry { AssetId = assetId, Quantity = -request.Quantity }, new Entry { AssetId = Asset.UsdId, Quantity = proceeds }],
                };
                var withdrawal = new Transaction
                {
                    PortfolioId = portfolioId,
                    Day = request.Day,
                    Kind = TransactionKind.Withdrawal,
                    DedupeKey = saleId + WithdrawalSuffix,
                    Entries = [new Entry { AssetId = Asset.UsdId, Quantity = -(proceeds - request.Fee) }],
                };

                if (request.Fee == 0)
                    return [sale, withdrawal];

                var fee = new Transaction
                {
                    PortfolioId = portfolioId,
                    Day = request.Day,
                    Kind = TransactionKind.Fee,
                    DedupeKey = saleId + FeeSuffix,
                    Entries = [new Entry { AssetId = Asset.UsdId, Quantity = -request.Fee }],
                };

                return [sale, fee, withdrawal];
            },
            sale => Item(sale.Id, sale.Day, ShareEntryKind.Sale, request.Quantity, request.PricePerShare, request.Fee),
            token);
    }

    public async Task<ShareEntryFailure?> DeleteShareEntry(Guid accountId, Guid entryId, CancellationToken token)
    {
        if (await this.AccountFailure(accountId, token) is { } failure)
            return failure;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);
        await locks.AcquireForTransaction(LockName.ShareEntry, token);

        var entry = await dbContext.Transactions
            .Where(stored => stored.Id == entryId
                && stored.Portfolio!.AccountId == accountId
                && stored.Portfolio.Name == Symbol
                && (stored.Kind == TransactionKind.Vesting || stored.Kind == TransactionKind.Sell))
            .Select(static stored => new DeletedEntry(stored.Id, stored.PortfolioId))
            .SingleOrDefaultAsync(token);

        if (entry is null)
            return ShareEntryFailure.EntryNotFound;

        string[] parts = [entry.EntryId + FeeSuffix, entry.EntryId + WithdrawalSuffix];

        await dbContext.Transactions
            .Where(stored => stored.Id == entry.EntryId || (stored.PortfolioId == entry.PortfolioId && parts.Contains(stored.DedupeKey)))
            .ExecuteDeleteAsync(token);

        if (await this.HoldingFailure(entry.PortfolioId, token) is { } negative)
            return negative;

        await dbContext.Portfolios
            .Where(portfolio => portfolio.Id == entry.PortfolioId && !dbContext.Transactions.Any(other => other.PortfolioId == portfolio.Id))
            .ExecuteDeleteAsync(token);

        await transaction.CommitAsync(token);
        logger.LogInformation("Share entry {EntryId} of account {AccountId} was deleted", entryId, accountId);

        return null;
    }

    /// <summary>
    /// Adds the transactions of one entry to the account's portfolio, creating it and the asset with the first entry;
    /// the first transaction is the entry.
    /// </summary>
    private async Task<ShareEntryResult> Write(
        Guid accountId,
        Func<Guid, Guid, IReadOnlyList<Transaction>> plan,
        Func<Transaction, ShareEntryItem> answer,
        CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);
        await locks.AcquireForTransaction(LockName.ShareEntry, token);

        var portfolioId = await this.ResolvePortfolio(accountId, token);
        var assetId = await this.ResolveAsset(token);
        var planned = plan(portfolioId, assetId);

        dbContext.Transactions.AddRange(planned);
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        if (await this.HoldingFailure(portfolioId, token) is { } negative)
            return negative;

        await transaction.CommitAsync(token);
        await this.AnnounceNewTransactions(planned);

        logger.LogInformation("Share entry {EntryId} of kind {Kind} was added to account {AccountId}", planned[0].Id, planned[0].Kind, accountId);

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

        priceDownloads.Notify();
    }

    private async Task<ShareEntryFailure?> AccountFailure(Guid accountId, CancellationToken token)
    {
        var platform = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .Select(static account => (Platform?)account.Platform)
            .SingleOrDefaultAsync(token);

        if (platform is null)
            return ShareEntryFailure.AccountNotFound;

        return platform == Platform.Ibi ? null : ShareEntryFailure.NotIbiAccount;
    }

    private ShareEntryFailure? DayFailure(DateOnly day)
    {
        return day < InvestmentHistoryService.FirstDay || day > PragueCalendar.Today(clock) ? ShareEntryFailure.DayOutOfRange : null;
    }

    private async Task<ShareEntryFailure?> HoldingFailure(Guid portfolioId, CancellationToken token)
    {
        var changes = await dbContext.Entries
            .Where(entry => entry.Transaction!.PortfolioId == portfolioId && entry.Asset!.Kind == AssetKind.Stock)
            .Select(static entry => new ShareChange(entry.Transaction!.Day, entry.Quantity))
            .ToListAsync(token);

        if (ShareHoldings.FirstNegativeDay(changes) is not null)
            return ShareEntryFailure.HoldingBelowZero;

        return changes.Sum(static change => change.Quantity) > ShareLimits.MaxQuantity ? ShareEntryFailure.HoldingAboveLimit : null;
    }

    private async Task<Guid> ResolvePortfolio(Guid accountId, CancellationToken token)
    {
        var portfolioId = await dbContext.Portfolios
            .Where(portfolio => portfolio.AccountId == accountId && portfolio.Name == Symbol)
            .Select(static portfolio => (Guid?)portfolio.Id)
            .SingleOrDefaultAsync(token);

        if (portfolioId is { } existing)
            return existing;

        var portfolio = new Portfolio { Id = Guid.CreateVersion7(), AccountId = accountId, Name = Symbol };

        dbContext.Portfolios.Add(portfolio);

        return portfolio.Id;
    }

    /// <summary>
    /// The shares are quoted in US dollars at Yahoo.
    /// </summary>
    private async Task<Guid> ResolveAsset(CancellationToken token)
    {
        var assetId = await dbContext.Assets
            .Where(static asset => asset.Kind == AssetKind.Stock && asset.Symbol == Symbol)
            .Select(static asset => (Guid?)asset.Id)
            .SingleOrDefaultAsync(token);

        if (assetId is { } existing)
            return existing;

        var asset = new Asset
        {
            Id = Guid.CreateVersion7(),
            Kind = AssetKind.Stock,
            Symbol = Symbol,
            QuoteAssetId = Asset.UsdId,
            PriceSource = PriceSource.Yahoo,
            PriceSymbol = Symbol,
        };

        dbContext.Assets.Add(asset);

        return asset.Id;
    }

    private static ShareEntryItem Item(StoredTransaction transaction, Dictionary<string, decimal> fees)
    {
        var shares = transaction.Entries.Where(static entry => entry.Kind == AssetKind.Stock).Sum(static entry => entry.Quantity);

        if (transaction.Kind == TransactionKind.Vesting)
            return Item(transaction.Id, transaction.Day, ShareEntryKind.Vesting, (int)shares, pricePerShare: null, fee: null);

        var proceeds = transaction.Entries.Where(static entry => entry.Kind == AssetKind.Currency).Sum(static entry => entry.Quantity);

        return Item(transaction.Id, transaction.Day, ShareEntryKind.Sale, (int)-shares, proceeds / -shares, fees.GetValueOrDefault(transaction.Id + FeeSuffix));
    }

    private static ShareEntryItem Item(Guid entryId, DateOnly day, ShareEntryKind kind, int quantity, decimal? pricePerShare, decimal? fee)
    {
        return new ShareEntryItem { Id = entryId, Day = day, Kind = kind, Quantity = quantity, PricePerShare = pricePerShare, Fee = fee };
    }

    private sealed record StoredTransaction(Guid Id, DateOnly Day, TransactionKind Kind, string? DedupeKey, DateTime Created, List<StoredEntry> Entries);

    private sealed record StoredEntry(AssetKind Kind, decimal Quantity);

    /// <summary>
    /// An entry to delete and its portfolio.
    /// </summary>
    private sealed record DeletedEntry(Guid EntryId, Guid PortfolioId);
}
