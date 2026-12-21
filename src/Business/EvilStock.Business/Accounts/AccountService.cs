using EvilBrains.EvilStock.Api.Contract.Accounts;
using EvilBrains.EvilStock.Business.Stocks;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EvilBrains.EvilStock.Business.Accounts;

internal sealed class AccountService(ApplicationDbContext dbContext, IStockService stocks) : IAccountService
{
    // A new stock asset saved with the account has a unique index of its own.
    private const string NameIndex = "IX_Accounts_UserId_Platform_Name";

    public async Task<IReadOnlyList<AccountItem>> ListAccounts(CancellationToken token)
    {
        // A name is unique within a platform and within an account.
        var ordered = dbContext.Accounts
            .OrderBy(static account => account.Platform)
            .ThenBy(static account => account.Name);

        return await this.Items(ordered).ToListAsync(token);
    }

    public async Task<AccountRenameResult> RenameAccount(Guid accountId, AccountUpdate request, CancellationToken token)
    {
        var name = InvestmentName.ParseOrDefault(request.Name);

        if (name is null)
            return AccountFailure.InvalidName;

        var platform = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .Select(static account => (Platform?)account.Platform)
            .SingleOrDefaultAsync(token);

        if (platform is null)
            return AccountFailure.NotFound;

        if (platform == Platform.Trading212)
            return AccountFailure.NotRenamable;

        try
        {
            await dbContext.Accounts
                .Where(account => account.Id == accountId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static account => account.Name, name), token);
        }
        catch (PostgresException exception) when (exception is { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: NameIndex })
        {
            return AccountFailure.DuplicateName;
        }

        var renamed = dbContext.Accounts.Where(account => account.Id == accountId);

        return await this.Items(renamed).SingleOrDefaultAsync(token) is { } item ? item : AccountFailure.NotFound;
    }

    private IQueryable<AccountItem> Items(IQueryable<Account> accounts)
    {
        return accounts
            .Select(account => new AccountItem
            {
                Id = account.Id,
                Platform = account.Platform,
                Name = account.Name,
                Share = account.ShareAsset == null
                    ? null
                    : new AccountShareItem
                    {
                        Symbol = account.ShareAsset.PriceSymbol!,
                        Name = account.ShareAsset.Name ?? account.ShareAsset.PriceSymbol!,
                        Exchange = account.ShareAsset.Exchange,
                        Currency = account.ShareAsset.QuoteAsset!.Symbol,
                    },
                Portfolios = account.Portfolios
                    .OrderBy(static portfolio => portfolio.Name)
                    .Select(portfolio => new PortfolioItem
                    {
                        Id = portfolio.Id,
                        Name = portfolio.Name,
                        CoinName = dbContext.Entries
                            .Where(entry => entry.Transaction!.PortfolioId == portfolio.Id && entry.Asset!.Kind == AssetKind.Crypto && entry.Asset.Symbol == portfolio.Name)
                            .Select(static entry => entry.Asset!.Name)
                            .FirstOrDefault(),
                    })
                    .ToList(),
            });
    }

    public async Task<AccountCreateResult> CreateAccount(AccountCreate request, CancellationToken token)
    {
        var name = InvestmentName.ParseOrDefault(request.Name);

        if (name is null)
            return AccountCreateFailure.InvalidName;

        var shares = request.Platform == Platform.EmployeeShares;

        if (shares && string.IsNullOrWhiteSpace(request.ShareSymbol))
            return AccountCreateFailure.ShareMissing;

        if (!shares && request.ShareSymbol is not null)
            return AccountCreateFailure.ShareNotAllowed;

        Asset? share = null;

        if (shares)
        {
            var resolved = await stocks.ResolveShareAsset(request.ShareSymbol!, token);

            if (resolved is StockRejection rejection)
                return rejection;

            if (resolved is StockFailure failure)
                return failure == StockFailure.NotFound ? AccountCreateFailure.ShareNotFound : AccountCreateFailure.ShareSourceUnavailable;

            share = (Asset)resolved.Value;
        }

        var account = new Account { Platform = request.Platform, Name = name, ShareAssetId = share?.Id };

        dbContext.Accounts.Add(account);

        try
        {
            await dbContext.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: NameIndex })
        {
            return AccountCreateFailure.DuplicateName;
        }

        return new AccountItem { Id = account.Id, Platform = account.Platform, Name = account.Name, Share = share is null ? null : await this.Share(share, token), Portfolios = [] };
    }

    private async Task<AccountShareItem> Share(Asset asset, CancellationToken token)
    {
        var currency = await dbContext.Assets
            .Where(quote => quote.Id == asset.QuoteAssetId)
            .Select(static quote => quote.Symbol)
            .SingleAsync(token);

        return new AccountShareItem { Symbol = asset.PriceSymbol!, Name = asset.Name ?? asset.PriceSymbol!, Exchange = asset.Exchange, Currency = currency };
    }
}
