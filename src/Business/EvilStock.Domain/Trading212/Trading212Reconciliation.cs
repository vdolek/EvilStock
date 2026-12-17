namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// Compares the stored balances with the source: the pieces of each Pie, the pieces outside Pies and the cash.
/// </summary>
public static class Trading212Reconciliation
{
    private const decimal PieceTolerance = 0.000001m;

    private const decimal CashTolerance = 0.01m;

    private const string OutsidePies = "Mimo Pies";

    /// <summary>
    /// One warning per difference, naming the portfolio, the instrument and both quantities.
    /// </summary>
    public static List<string> Compare(Trading212ReconciliationInput input)
    {
        var warnings = new List<string>();

        if (input.PiesRead)
        {
            var piesById = input.Pies.ToDictionary(static pie => pie.Settings.Id);
            var pieIds = piesById.Keys
                .Concat(input.Balances
                    .Where(static balance => balance is { PieId: not null, Ticker: not null })
                    .Select(static balance => balance.PieId!.Value))
                .Distinct();

            foreach (var pieId in pieIds.Order())
            {
                var reported = piesById.TryGetValue(pieId, out var pie)
                    ? pie.Instruments.ToDictionary(static instrument => instrument.Ticker, static instrument => instrument.OwnedQuantity, StringComparer.Ordinal)
                    : [];

                warnings.AddRange(ComparePieces(pie?.Settings.Name ?? string.Create(CultureInfo.InvariantCulture, $"Pie {pieId}"), Stored(input.Balances, pieId), reported));
            }
        }

        var outside = input.Positions.ToDictionary(static position => position.Instrument.Ticker, static position => position.Quantity - position.QuantityInPies, StringComparer.Ordinal);

        warnings.AddRange(ComparePieces(OutsidePies, Stored(input.Balances, pieId: null), outside));

        var cash = input.Summary.Cash;
        var reportedCash = cash.AvailableToTrade + cash.ReservedForOrders + cash.InPies;
        var storedCash = input.Balances
            .Where(balance => balance is { PieId: null, Ticker: null } && string.Equals(balance.Currency, input.Summary.Currency, StringComparison.Ordinal))
            .Sum(static balance => balance.Quantity);

        if (Math.Abs(storedCash - reportedCash) > CashTolerance)
            warnings.Add(Difference(input.CashPortfolioName, input.Summary.Currency, storedCash, reportedCash));

        return warnings;
    }

    private static Dictionary<string, decimal> Stored(IReadOnlyList<Trading212Balance> balances, long? pieId)
    {
        return balances
            .Where(balance => balance.PieId == pieId && balance.Ticker is not null)
            .GroupBy(static balance => balance.Ticker!, StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.Sum(static balance => balance.Quantity), StringComparer.Ordinal);
    }

    private static IEnumerable<string> ComparePieces(string portfolio, Dictionary<string, decimal> stored, Dictionary<string, decimal> reported)
    {
        return stored.Keys
            .Union(reported.Keys, StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .Select(ticker => (Ticker: ticker, Stored: stored.GetValueOrDefault(ticker), Reported: reported.GetValueOrDefault(ticker)))
            .Where(static pair => Math.Abs(pair.Stored - pair.Reported) > PieceTolerance)
            .Select(pair => Difference(portfolio, pair.Ticker, pair.Stored, pair.Reported));
    }

    private static string Difference(string portfolio, string what, decimal stored, decimal reported)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{portfolio}, {what}: v evidenci {stored:0.########}, v Trading 212 {reported:0.########}");
    }
}
