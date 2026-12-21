namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// How a projection estimates the mean return: anchored to the prior of the selection's asset kinds, from the history
/// alone, or from the prior alone.
/// </summary>
public enum ProjectionModel
{
    Anchored,

    History,

    Prior,
}
