namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// An order and one of its fills; an order never filled has none.
/// </summary>
public sealed record Trading212OrderItem(Trading212Order Order, Trading212Fill? Fill = null);
