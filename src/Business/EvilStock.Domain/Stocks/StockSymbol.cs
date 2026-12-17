namespace EvilBrains.EvilStock.Domain.Stocks;

/// <summary>
/// The symbol Yahoo Finance knows a stock by.
/// </summary>
public static class StockSymbol
{
    public const int MaxLength = 32;

    /// <summary>
    /// The trimmed symbol in capitals, or <see langword="null"/> when it is empty, holds anything but letters, digits
    /// and <c>. - ^ =</c> or is longer than <see cref="MaxLength"/>.
    /// </summary>
    public static string? ParseOrDefault(string? symbol)
    {
        var trimmed = symbol?
            .Trim()
            .ToUpperInvariant();

        if (trimmed is null or { Length: 0 or > MaxLength })
            return null;

        return trimmed.All(static character => char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '^' or '=') ? trimmed : null;
    }
}
