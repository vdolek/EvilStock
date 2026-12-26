namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// <c>Unpaired</c> lists the transfers taken as a deposit or a withdrawal for want of their other side that the user has
/// not confirmed, in the order booked; <c>Values</c> has the value of the day of each transfer but dust, none where an
/// asset had no price.
/// </summary>
public sealed record TransferSet(IReadOnlyList<Guid> Unpaired, IReadOnlyDictionary<Guid, decimal?> Values);
