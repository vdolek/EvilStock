using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Trezor;

/// <summary>
/// A transaction an export brings to the portfolio of its coin, moving <c>Quantity</c> of it, negative where it leaves;
/// <c>Row</c> is the first row it books.
/// </summary>
public sealed record TrezorTransaction(TrezorRow Row, string Coin, TransactionKind Kind, string DedupeKey, decimal Quantity);
