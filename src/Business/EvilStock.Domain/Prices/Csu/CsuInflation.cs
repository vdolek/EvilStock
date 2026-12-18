namespace EvilBrains.EvilStock.Domain.Prices.Csu;

/// <summary>
/// The monthly change of the Czech consumer price index, dataset <c>CEN0101HT02</c> of the ČSÚ DataStat.
/// </summary>
public static class CsuInflation
{
    private const string MonthDimension = "CasM";

    private const string IndicatorDimension = "IndicatorType";

    // The change of the index against the previous month, in %.
    private const string MonthlyChange = "6134J07";

    /// <summary>
    /// The change in % dated the last day of its month, by month; a month without a value is left out. Throws a
    /// <see cref="FormatException"/> on a dataset without the month dimension or the indicator.
    /// </summary>
    public static IReadOnlyList<DayClose> Read(CsuDataset dataset)
    {
        var months = Category(dataset, MonthDimension);
        var indicators = Category(dataset, IndicatorDimension);

        if (!indicators.Index.TryGetValue(MonthlyChange, out var indicator))
            throw new FormatException("The dataset has no monthly change of the consumer price index.");

        var strides = new int[dataset.Id.Count];
        var stride = 1;

        for (var position = dataset.Id.Count - 1; position >= 0; position--)
        {
            strides[position] = stride;
            stride *= dataset.Size[position];
        }

        if (dataset.Size.Count != dataset.Id.Count || dataset.Value.Count != stride || dataset.Size.Where((size, position) => !IsReadDimension(dataset.Id[position]) && size != 1).Any())
            throw new FormatException("The dataset has values of another shape.");

        var monthStride = strides[Position(dataset, MonthDimension)];
        var indicatorOffset = indicator * strides[Position(dataset, IndicatorDimension)];
        var changes = new List<DayClose>();

        foreach (var (code, index) in months.Index)
        {
            if (dataset.Value[(index * monthStride) + indicatorOffset] is not { } change)
                continue;

            if (!DateOnly.TryParseExact(code, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var month))
                throw new FormatException("A month of the dataset is not a month.");

            changes.Add(new DayClose(month.AddMonths(1).AddDays(-1), change));
        }

        return changes.OrderBy(static change => change.Day).ToArray();
    }

    private static bool IsReadDimension(string id)
    {
        return string.Equals(id, MonthDimension, StringComparison.Ordinal) || string.Equals(id, IndicatorDimension, StringComparison.Ordinal);
    }

    private static int Position(CsuDataset dataset, string id)
    {
        return dataset.Id.ToList().IndexOf(id);
    }

    private static CsuCategory Category(CsuDataset dataset, string id)
    {
        if (Position(dataset, id) < 0 || !dataset.Dimension.TryGetValue(id, out var dimension))
            throw new FormatException($"The dataset has no dimension {id}.");

        return dimension.Category;
    }
}
