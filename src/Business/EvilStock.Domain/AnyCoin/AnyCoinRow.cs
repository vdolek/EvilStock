namespace EvilBrains.EvilStock.Domain.AnyCoin;

/// <summary>
/// A purchase of an AnyCoin export: <c>Quantity</c> of <c>Coin</c> bought for <c>Paid</c> koruna on <c>Day</c> in
/// Prague. <c>Uid</c> is AnyCoin's identifier of the order.
/// </summary>
public sealed record AnyCoinRow(int Line, string Uid, DateOnly Day, string Coin, decimal Quantity, decimal Paid, IReadOnlyList<string> Columns);
