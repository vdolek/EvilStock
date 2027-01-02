namespace EvilBrains.EvilStock.Domain.Portu;

public static class PortuImport
{
    /// <summary>
    /// The rows not imported before, given the id of each row's portfolio.
    /// </summary>
    public static List<PortuRow> NewRows(IReadOnlyList<PortuRow> rows, IReadOnlyDictionary<string, Guid> portfolioIds, IReadOnlyList<KnownRow> known)
    {
        var knownKeys = known
            .Select(static row => (row.PortfolioId, row.DedupeKey))
            .ToHashSet();

        return rows.Where(row => !knownKeys.Contains((portfolioIds[row.Portfolio], row.DedupeKey))).ToList();
    }

    /// <summary>
    /// The rows imported before from the days between the file's first and last that the file does not hold; a renamed
    /// portfolio or a row written another way is one.
    /// </summary>
    public static List<KnownRow> MissingRows(IReadOnlyList<PortuRow> rows, IReadOnlyDictionary<string, Guid> portfolioIds, IReadOnlyList<KnownRow> known)
    {
        if (rows.Count == 0)
            return [];

        var first = rows.Min(static row => row.Day);
        var last = rows.Max(static row => row.Day);
        var inFile = rows
            .Select(row => (portfolioIds[row.Portfolio], row.DedupeKey))
            .ToHashSet();

        return known.Where(row => row.Day >= first && row.Day <= last && !inFile.Contains((row.PortfolioId, row.DedupeKey))).ToList();
    }

    /// <summary>
    /// The portfolio names of the rows that no portfolio of the account carries yet; a name that a portfolio of
    /// another Portu account carries refuses the file.
    /// </summary>
    public static List<string> MissingPortfolios(Guid accountId, IReadOnlyList<PortuRow> rows, IReadOnlyList<PortuPortfolio> existing)
    {
        if (existing.FirstOrDefault(portfolio => portfolio.AccountId != accountId) is { } foreign)
        {
            var line = rows.First(row => string.Equals(row.Portfolio, foreign.Name, StringComparison.Ordinal)).Line;

            throw new PortuFormatException(line, "Portfolio tohoto názvu patří jinému účtu Portu.");
        }

        return rows
            .Select(static row => row.Portfolio)
            .Distinct(StringComparer.Ordinal)
            .Where(name => !existing.Any(portfolio => string.Equals(portfolio.Name, name, StringComparison.Ordinal)))
            .ToList();
    }
}
