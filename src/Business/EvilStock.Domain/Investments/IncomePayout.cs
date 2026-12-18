namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A payout to a selected portfolio in CZK. A dividend from an asset carries the pieces of the asset the selection held
/// at the end of its day and the split factor of the asset by then; <c>Priced</c> is false for a staking reward without
/// a price.
/// </summary>
internal sealed record IncomePayout(
    DateOnly Day,
    IncomeKind Kind,
    string Key,
    string? AssetKey,
    Guid PortfolioId,
    decimal Net,
    decimal Tax,
    decimal Held,
    decimal SplitFactor,
    bool Priced);
