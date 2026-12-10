using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Prices;

public sealed record CryptoPriceSymbol(PriceSource Source, string Symbol);
