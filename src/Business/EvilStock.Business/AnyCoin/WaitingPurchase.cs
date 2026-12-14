using EvilBrains.EvilStock.Domain.AnyCoin;

namespace EvilBrains.EvilStock.Business.AnyCoin;

/// <summary>
/// A purchase without its arrival and the row it came in.
/// </summary>
internal sealed record WaitingPurchase(AnyCoinPurchase Purchase, AnyCoinRow Row);
