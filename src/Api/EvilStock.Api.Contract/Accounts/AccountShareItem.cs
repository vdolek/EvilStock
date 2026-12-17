namespace EvilBrains.EvilStock.Api.Contract.Accounts;

/// <summary>
/// The stock of an employee shares account; the symbol is Yahoo Finance's, the currency the one it is quoted in.
/// </summary>
public sealed record AccountShareItem
{
    public required string Symbol { get; init; }

    public required string Name { get; init; }

    public string? Exchange { get; init; }

    public required string Currency { get; init; }
}
