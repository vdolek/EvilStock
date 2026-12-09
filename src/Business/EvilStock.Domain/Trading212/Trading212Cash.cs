namespace EvilBrains.EvilStock.Domain.Trading212;

public sealed record Trading212Cash(decimal AvailableToTrade, decimal ReservedForOrders, decimal InPies);
