using EvilBrains.EvilStock.Api.Contract.Taxes;

namespace EvilBrains.EvilStock.Business.Taxes;

/// <summary>
/// How the employee share grants of an account are taxed, year by year.
/// </summary>
public interface IShareTaxYearService
{
    public Task<ShareTaxYearsResult> ListShareTaxYears(Guid accountId, CancellationToken token);

    /// <summary>
    /// Sets the taxation of the year, replacing what was set.
    /// </summary>
    public Task<ShareTaxYearResult> SetShareTaxYear(Guid accountId, int year, ShareTaxYearSetting request, CancellationToken token);

    /// <summary>
    /// <see langword="null"/> when deleted.
    /// </summary>
    public Task<ShareTaxYearFailure?> DeleteShareTaxYear(Guid accountId, int year, CancellationToken token);
}
