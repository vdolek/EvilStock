namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A flow into a selection, negative out of it, in CZK, counted from <c>Offset</c> days after the start of its period.
/// </summary>
public sealed record DayFlow(int Offset, decimal Amount);
