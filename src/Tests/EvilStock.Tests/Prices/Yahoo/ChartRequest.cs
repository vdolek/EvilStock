namespace EvilBrains.EvilStock.Tests.Prices.Yahoo;

/// <summary>
/// A chart the fake client was asked for.
/// </summary>
internal sealed record ChartRequest(string Symbol, DateOnly From);
