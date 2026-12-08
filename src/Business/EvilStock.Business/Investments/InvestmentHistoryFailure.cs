namespace EvilBrains.EvilStock.Business.Investments;

public enum InvestmentHistoryFailure
{
    FromAfterTo = 0,

    /// <summary>
    /// From before <see cref="InvestmentHistoryService.FirstDay"/> or to after today.
    /// </summary>
    OutOfRange = 1,
}
