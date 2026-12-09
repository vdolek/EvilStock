namespace EvilBrains.EvilStock.Domain.Prices;

public sealed record DayClose(DateOnly Day, decimal Close);
