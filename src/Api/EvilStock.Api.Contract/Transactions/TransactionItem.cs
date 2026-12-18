using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Transactions;

/// <summary>
/// A row of the list, in CZK at its value of the day. A transfer goes from the portfolio to the other one; a buy paid
/// from another portfolio names it as the other one. The amount is signed as the portfolio sees it, positive for a
/// transfer; the currency amount is the same in the currency of the cash.
/// </summary>
public sealed record TransactionItem
{
    /// <summary>
    /// The transactions of the row; a paired transfer has both sides, a row of a day all its transactions.
    /// </summary>
    public required IReadOnlyList<Guid> TransactionIds { get; init; }

    public required DateOnly Day { get; init; }

    public required JournalKind Kind { get; init; }

    public required JournalGroup Group { get; init; }

    public required Guid PortfolioId { get; init; }

    public required string Portfolio { get; init; }

    public required string Account { get; init; }

    public required Platform Platform { get; init; }

    public Guid? OtherPortfolioId { get; init; }

    public string? OtherPortfolio { get; init; }

    public string? OtherAccount { get; init; }

    /// <summary>
    /// What the row is about: the asset traded, received or earned on, or the cash.
    /// </summary>
    public TransactionAssetItem? Asset { get; init; }

    public decimal? Quantity { get; init; }

    /// <summary>
    /// What an exchange gave.
    /// </summary>
    public TransactionAssetItem? GivenAsset { get; init; }

    public decimal? GivenQuantity { get; init; }

    /// <summary>
    /// Of one piece.
    /// </summary>
    public decimal? Price { get; init; }

    public required decimal Amount { get; init; }

    /// <summary>
    /// The symbol of the currency of the cash.
    /// </summary>
    public string? Currency { get; init; }

    public decimal? CurrencyAmount { get; init; }

    /// <summary>
    /// Of one piece, in the currency of the cash.
    /// </summary>
    public decimal? CurrencyPrice { get; init; }

    /// <summary>
    /// What a buy or a sale paid the platform, in the currency of the cash.
    /// </summary>
    public decimal? Fee { get; init; }

    /// <summary>
    /// The profit pieces leaving the records realized; none where nothing left.
    /// </summary>
    public decimal? Realized { get; init; }

    public string? Note { get; init; }

    /// <summary>
    /// The blockchain transaction of the row in an explorer, where its source knows it.
    /// </summary>
    public string? ExplorerUrl { get; init; }
}
