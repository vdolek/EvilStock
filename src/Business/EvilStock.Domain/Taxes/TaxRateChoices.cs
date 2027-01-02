namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// Which rate kind a year takes, for the report of the year and for the cost of the shares granted in it.
/// </summary>
public static class TaxRateChoices
{
    public static TaxRateComparison Compare(TaxReportInput input, decimal taxRate)
    {
        var daily = TaxReport.Calculate(input, TaxRateKind.Daily, taxRate);
        var uniform = TaxReport.Calculate(input, TaxRateKind.Uniform, taxRate);
        var better = uniform.Fallback || daily.Estimate <= uniform.Estimate ? TaxRateKind.Daily : TaxRateKind.Uniform;

        return new TaxRateComparison(daily, uniform, better);
    }

    /// <summary>
    /// The rate of each allocation year before the input's year. The years go from the oldest, so the estimate that
    /// decides a year without a choice depends only on the years already decided.
    /// </summary>
    public static Dictionary<int, TaxGrantRate> GrantRates(
        TaxReportInput input,
        IReadOnlyDictionary<int, TaxRateKind> chosen,
        Func<int, IReadOnlyDictionary<Guid, decimal>> shareRates,
        decimal taxRate)
    {
        var rates = new Dictionary<int, TaxGrantRate>();

        foreach (var year in input.Lots.Grants.Select(static grant => grant.Day.Year).Where(year => year < input.Year).Distinct().Order().ToList())
        {
            var comparison = Compare(input with { Year = year, ShareRates = shareRates(year), GrantRates = rates }, taxRate);
            TaxRateKind? choice = chosen.TryGetValue(year, out var kind) ? kind : null;

            rates[year] = new TaxGrantRate(comparison.Kind(choice), choice is not null || comparison.Uniform.Fallback);
        }

        return rates;
    }
}
