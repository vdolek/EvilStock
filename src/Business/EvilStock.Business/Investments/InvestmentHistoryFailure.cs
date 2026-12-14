namespace EvilBrains.EvilStock.Business.Investments;

public enum InvestmentHistoryFailure
{
    FromAfterTo = 0,

    /// <summary>
    /// From before <see cref="InvestmentHistoryService.FirstDay"/>.
    /// </summary>
    FromOutOfRange = 1,

    /// <summary>
    /// To before <see cref="InvestmentHistoryService.FirstDay"/> or after today.
    /// </summary>
    ToOutOfRange = 2,

    /// <summary>
    /// Portfolios together with tags.
    /// </summary>
    MixedSelection = 3,
}
