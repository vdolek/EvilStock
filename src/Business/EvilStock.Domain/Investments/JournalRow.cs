namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A row of the transaction list, in CZK at its value of the day. <c>AssetId</c> is what the row is about: the asset
/// traded, received or earned on, or the cash where there is nothing else; <c>Quantity</c> its pieces. An exchange
/// names what it gave in <c>GivenAssetId</c>. <c>CurrencyId</c> and <c>CurrencyAmount</c> are its cash in the cash's own
/// currency, signed as the portfolio sees it; <c>Amount</c> is signed the same way, positive for a transfer.
/// </summary>
public sealed record JournalRow(
    IReadOnlyList<Guid> TransactionIds,
    DateOnly Day,
    JournalKind Kind,
    Guid PortfolioId,
    Guid? OtherPortfolioId,
    Guid? AssetId,
    decimal? Quantity,
    Guid? GivenAssetId,
    decimal? GivenQuantity,
    Guid? CurrencyId,
    decimal? CurrencyAmount,
    decimal Amount,
    decimal Realized,
    decimal? Fee,
    string? Note);
