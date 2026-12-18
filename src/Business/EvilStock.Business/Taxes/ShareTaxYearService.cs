using EvilBrains.EvilStock.Api.Contract.Taxes;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EvilBrains.EvilStock.Business.Taxes;

internal sealed class ShareTaxYearService(ApplicationDbContext dbContext, TimeProvider clock) : IShareTaxYearService
{
    private const int FirstYear = 2000;

    public async Task<ShareTaxYearsResult> ListShareTaxYears(Guid accountId, CancellationToken token)
    {
        if (!await this.ShareAccountExists(accountId, token))
            return ShareTaxYearFailure.AccountNotFound;

        var settings = await dbContext.ShareTaxYears
            .Where(stored => stored.AccountId == accountId)
            .ToDictionaryAsync(static stored => stored.Year, Setting, token);
        var incomes = await this.Incomes(accountId, token);

        return new ShareTaxYearsItem
        {
            Years =
            [
                .. settings.Keys
                    .Union(incomes.Keys)
                    .OrderDescending()
                    .Select(year => Item(year, settings.GetValueOrDefault(year), incomes.GetValueOrDefault(year))),
            ],
            Defaults = [.. Enum.GetValues<ShareTaxMethod>().Select(static method => Contract(ShareTaxRate.Defaults(method)))],
        };
    }

    public async Task<ShareTaxYearResult> SetShareTaxYear(Guid accountId, int year, ShareTaxYearSetting request, CancellationToken token)
    {
        if (!this.ValidYear(year))
            return ShareTaxYearFailure.InvalidYear;

        if (!await this.ShareAccountExists(accountId, token))
            return ShareTaxYearFailure.AccountNotFound;

        if (await this.Update(accountId, year, request, token) == 0)
        {
            dbContext.ShareTaxYears.Add(new ShareTaxYear
            {
                Id = Guid.CreateVersion7(),
                AccountId = accountId,
                Year = year,
                Method = request.Method,
                IncomeTaxRate = request.IncomeTaxRate,
                SocialRate = request.SocialRate,
                SocialBase = request.SocialBase,
                HealthRate = request.HealthRate,
                HealthBase = request.HealthBase,
                AboveSocialMaximum = request.AboveSocialMaximum,
            });

            try
            {
                await dbContext.SaveChangesAsync(token);
            }
            catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                // Another request added the year first; this one replaces it.
                dbContext.ChangeTracker.Clear();
                await this.Update(accountId, year, request, token);
            }
        }

        var incomes = await this.Incomes(accountId, token);

        return Item(year, Domain(request), incomes.GetValueOrDefault(year));
    }

    public async Task<ShareTaxYearFailure?> DeleteShareTaxYear(Guid accountId, int year, CancellationToken token)
    {
        if (!await this.ShareAccountExists(accountId, token))
            return ShareTaxYearFailure.AccountNotFound;

        var deleted = await dbContext.ShareTaxYears
            .Where(stored => stored.AccountId == accountId && stored.Year == year)
            .ExecuteDeleteAsync(token);

        return deleted == 0 ? ShareTaxYearFailure.YearNotFound : null;
    }

    private static ShareTaxYearItem Item(int year, ShareTaxSetting? setting, decimal income)
    {
        var marginal = setting is null ? (decimal?)null : ShareTaxRate.Marginal(setting);

        return new ShareTaxYearItem
        {
            Year = year,
            Setting = setting is null ? null : Contract(setting),
            Marginal = marginal,
            Income = income,
            Tax = income * marginal,
        };
    }

    private static ShareTaxSetting Setting(ShareTaxYear stored)
    {
        return new ShareTaxSetting(stored.Method, stored.IncomeTaxRate, stored.SocialRate, stored.SocialBase, stored.HealthRate, stored.HealthBase, stored.AboveSocialMaximum);
    }

    private static ShareTaxSetting Domain(ShareTaxYearSetting request)
    {
        return new ShareTaxSetting(request.Method, request.IncomeTaxRate, request.SocialRate, request.SocialBase, request.HealthRate, request.HealthBase, request.AboveSocialMaximum);
    }

    private static ShareTaxYearSetting Contract(ShareTaxSetting setting)
    {
        return new ShareTaxYearSetting
        {
            Method = setting.Method,
            IncomeTaxRate = setting.IncomeTaxRate,
            SocialRate = setting.SocialRate,
            SocialBase = setting.SocialBase,
            HealthRate = setting.HealthRate,
            HealthBase = setting.HealthBase,
            AboveSocialMaximum = setting.AboveSocialMaximum,
        };
    }

    private bool ValidYear(int year)
    {
        return year >= FirstYear && year <= PragueCalendar.Today(clock).Year + 1;
    }

    private async Task<bool> ShareAccountExists(Guid accountId, CancellationToken token)
    {
        return await dbContext.Accounts.AnyAsync(account => account.Id == accountId && account.Platform == Platform.EmployeeShares, token);
    }

    private async Task<int> Update(Guid accountId, int year, ShareTaxYearSetting request, CancellationToken token)
    {
        return await dbContext.ShareTaxYears
            .Where(stored => stored.AccountId == accountId && stored.Year == year)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static stored => stored.Method, request.Method)
                    .SetProperty(static stored => stored.IncomeTaxRate, request.IncomeTaxRate)
                    .SetProperty(static stored => stored.SocialRate, request.SocialRate)
                    .SetProperty(static stored => stored.SocialBase, request.SocialBase)
                    .SetProperty(static stored => stored.HealthRate, request.HealthRate)
                    .SetProperty(static stored => stored.HealthBase, request.HealthBase)
                    .SetProperty(static stored => stored.AboveSocialMaximum, request.AboveSocialMaximum),
                token);
    }

    /// <summary>
    /// The income from the account's grants by year, in CZK at the daily ČNB rate.
    /// </summary>
    private async Task<Dictionary<int, decimal>> Incomes(Guid accountId, CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var accounts = await dbContext.Portfolios.ToDictionaryAsync(static portfolio => portfolio.Id, static portfolio => portfolio.AccountId, token);
        var inputs = await HistoryInputs.Load(dbContext, today, token);
        var lots = TaxLots.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, accounts, today);
        var rates = new TaxRates(inputs.Assets, inputs.Prices, today);

        return lots.Grants
            .Where(grant => grant.AccountId == accountId && grant.Value is not null)
            .GroupBy(static grant => grant.Day.Year)
            .ToDictionary(
                static group => group.Key,
                group => group.Sum(grant => grant.Value!.Amount * (rates.Daily(grant.Value.CurrencyId, grant.Day) ?? 0)));
    }
}
