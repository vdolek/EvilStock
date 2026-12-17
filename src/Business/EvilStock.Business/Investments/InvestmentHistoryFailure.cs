namespace EvilBrains.EvilStock.Business.Investments;

public enum InvestmentHistoryFailure
{
    FromAfterTo,

    /// <summary>
    /// From before <see cref="InvestmentSelection.FirstDay"/>.
    /// </summary>
    FromOutOfRange,

    /// <summary>
    /// To before <see cref="InvestmentSelection.FirstDay"/> or after today.
    /// </summary>
    ToOutOfRange,

    /// <summary>
    /// Portfolios together with tags.
    /// </summary>
    MixedSelection,
}
