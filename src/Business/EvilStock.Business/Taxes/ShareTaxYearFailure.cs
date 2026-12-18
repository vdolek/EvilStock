namespace EvilBrains.EvilStock.Business.Taxes;

public enum ShareTaxYearFailure
{
    /// <summary>
    /// No employee shares account of this id.
    /// </summary>
    AccountNotFound,

    /// <summary>
    /// A year outside 2000 to next year.
    /// </summary>
    InvalidYear,

    YearNotFound,
}
