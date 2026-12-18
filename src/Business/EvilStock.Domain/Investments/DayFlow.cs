namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The net flow into a selection on the day <c>Offset</c> days after the day before its period, in CZK.
/// </summary>
public sealed record DayFlow(int Offset, decimal Amount);
