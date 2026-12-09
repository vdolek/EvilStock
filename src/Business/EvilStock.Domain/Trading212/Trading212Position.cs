namespace EvilBrains.EvilStock.Domain.Trading212;

public sealed record Trading212Position(Trading212Instrument Instrument, decimal Quantity, decimal QuantityInPies);
