namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The name of an account or a portfolio.
/// </summary>
public static class InvestmentName
{
    public const int MaxLength = 100;

    /// <summary>
    /// The trimmed name, or <see langword="null"/> when nothing remains or it is longer than <see cref="MaxLength"/>.
    /// </summary>
    public static string? ParseOrDefault(string name)
    {
        var trimmed = name.Trim();

        return trimmed.Length is 0 or > MaxLength ? null : trimmed;
    }
}
