using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.Assets;

internal sealed record PortfolioName(Guid Id, string Name, Platform Platform, string Account);
