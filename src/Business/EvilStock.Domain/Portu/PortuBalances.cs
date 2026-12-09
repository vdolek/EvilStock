namespace EvilBrains.EvilStock.Domain.Portu;

public static class PortuBalances
{
    /// <summary>
    /// For each holding the first end of a day on which it is less than nothing.
    /// </summary>
    public static List<string> Negative(IReadOnlyList<HoldingChange> changes)
    {
        var warnings = new List<string>();

        foreach (var holding in changes.GroupBy(static change => (change.Portfolio, change.Symbol, change.AssetId)).OrderBy(static holding => holding.Key))
        {
            var balance = 0m;

            foreach (var change in holding.OrderBy(static change => change.Day))
            {
                balance += change.Quantity;

                if (balance < 0)
                {
                    warnings.Add(string.Create(CultureInfo.InvariantCulture, $"{holding.Key.Portfolio}: {holding.Key.Symbol} je {change.Day:yyyy-MM-dd} v mínusu"));

                    break;
                }
            }
        }

        return warnings;
    }
}
