namespace EvilBrains.EvilStock.Business.Projections;

public enum ProjectionFailure
{
    /// <summary>
    /// From before 2000-01-01 or after today.
    /// </summary>
    FromOutOfRange,

    ToNotInFuture,

    /// <summary>
    /// To more than 30 years after today.
    /// </summary>
    ToTooFar,

    /// <summary>
    /// Portfolios together with tags.
    /// </summary>
    MixedSelection,
}
