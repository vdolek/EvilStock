namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// How a projection estimates the mean return: anchored to the prior of the selection's asset kinds, or from the history
/// alone.
/// </summary>
public enum ProjectionModel
{
    Anchored,

    History,
}
