namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The months of a forecast and the forecast of each row by its key.
/// </summary>
internal sealed record IncomeForecastSet(IReadOnlyList<IncomeMonth> Months, IReadOnlyDictionary<string, decimal> Rows);
