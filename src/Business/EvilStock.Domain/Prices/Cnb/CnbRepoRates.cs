namespace EvilBrains.EvilStock.Domain.Prices.Cnb;

/// <summary>
/// The history of the ČNB two-week repo rate, <c>www.cnb.cz/cs/casto-kladene-dotazy/.galleries/vyvoj_repo_historie.txt</c>.
/// </summary>
public static class CnbRepoRates
{
    private const string Header = "PLATNA_OD|CNB_REPO_SAZBA_V_%";

    private static readonly CultureInfo Czech = CultureInfo.GetCultureInfo("cs-CZ");

    /// <summary>
    /// The rate in % from each day it took effect; throws a <see cref="FormatException"/> on a text of another shape.
    /// </summary>
    public static IReadOnlyList<DayClose> Parse(string text)
    {
        var lines = text
            .TrimStart('\uFEFF')
            .Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        if (lines.Length < 2 || !string.Equals(lines[0], Header, StringComparison.Ordinal))
            throw new FormatException("The repo rates have no header or no rate.");

        return lines.Skip(1).Select(Rate).ToArray();
    }

    private static DayClose Rate(string line)
    {
        var parts = line.Split('|');

        if (parts.Length != 2
            || !DateOnly.TryParseExact(parts[0], "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            || !decimal.TryParse(parts[1], NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, Czech, out var rate))
        {
            throw new FormatException("A repo rate is not a day and a rate.");
        }

        return new DayClose(day, rate);
    }
}
