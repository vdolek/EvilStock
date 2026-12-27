namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The income of the 12 calendar months after the month of today: a dividend of the last 12 months per piece times the
/// pieces held today in the month of the same number, the interest of the last whole month and the average staking of
/// the three last whole months in every month.
/// </summary>
internal static class IncomeForecast
{
    public const int MonthCount = 12;

    private const int StakingMonths = 3;

    /// <summary>
    /// The forecast from the payouts so far; <paramref name="held"/> and <paramref name="splitFactor"/> answer the pieces
    /// of an asset the selection holds today and the split factor of the asset today.
    /// </summary>
    public static IncomeForecastSet Calculate(IReadOnlyList<IncomePayout> payouts, Func<string, decimal> held, Func<string, decimal> splitFactor, DateOnly today)
    {
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var months = Enumerable.Range(1, MonthCount).Select(thisMonth.AddMonths).ToList();
        var amounts = months.ConvertAll(static _ => new Dictionary<IncomeKind, decimal>());
        var rows = new Dictionary<string, decimal>(StringComparer.Ordinal);

        void Add(int month, IncomePayout payout, decimal amount)
        {
            amounts[month][payout.Kind] = amounts[month].GetValueOrDefault(payout.Kind) + amount;
            rows[payout.Key] = rows.GetValueOrDefault(payout.Key) + amount;
        }

        // The month of today counts from this year once it has a payout, else from last year.
        var dividends = payouts
            .Where(payout => payout is { Kind: IncomeKind.Dividend, AssetKey: not null } && payout.Held != 0 && payout.Day >= thisMonth.AddMonths(-MonthCount) && payout.Day <= today)
            .GroupBy(static payout => (payout.Key, payout.Day.Month));

        foreach (var group in dividends)
        {
            var year = group.Max(static payout => payout.Day.Year);
            var month = months.FindIndex(month => month.Month == group.Key.Month);

            foreach (var payout in group.Where(payout => payout.Day.Year == year))
            {
                var pieces = payout.Held * splitFactor(payout.AssetKey!) / payout.SplitFactor;

                Add(month, payout, payout.Net / pieces * held(payout.AssetKey!));
            }
        }

        foreach (var payout in payouts.Where(payout => payout.Kind == IncomeKind.Interest && payout.Day >= thisMonth.AddMonths(-1) && payout.Day < thisMonth))
        {
            for (var month = 0; month < MonthCount; month++)
                Add(month, payout, payout.Net);
        }

        foreach (var payout in payouts.Where(payout => payout.Kind == IncomeKind.Staking && payout.Day >= thisMonth.AddMonths(-StakingMonths) && payout.Day < thisMonth))
        {
            for (var month = 0; month < MonthCount; month++)
                Add(month, payout, payout.Net / StakingMonths);
        }

        var forecast = months.ConvertAll(month =>
        {
            var kinds = amounts[months.IndexOf(month)];

            return new IncomeMonth(
                month,
                month.AddMonths(1).AddDays(-1),
                Forecast: true,
                kinds.GetValueOrDefault(IncomeKind.Dividend),
                kinds.GetValueOrDefault(IncomeKind.Interest),
                kinds.GetValueOrDefault(IncomeKind.Staking),
                WithheldTax: null,
                Average: null);
        });

        return new IncomeForecastSet(forecast, rows);
    }
}
