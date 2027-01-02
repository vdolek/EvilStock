namespace EvilBrains.EvilStock.Tests.Investments;

/// <summary>
/// The state of every portfolio at the end of a day. <c>Overnight</c> holds the quantities of the day before after the
/// day's splits; <c>Rates</c> and <c>PreviousRates</c> the price of each asset in CZK.
/// </summary>
internal sealed record ReferenceLedgerDay(
    IReadOnlyDictionary<Guid, decimal> Rates,
    IReadOnlyDictionary<Guid, decimal> PreviousRates,
    IReadOnlyDictionary<Guid, decimal> Closes,
    IReadOnlyDictionary<(Guid PortfolioId, Guid AssetId), decimal> Quantities,
    IReadOnlyDictionary<(Guid PortfolioId, Guid AssetId), decimal> Costs,
    IReadOnlyDictionary<(Guid PortfolioId, Guid AssetId), decimal> Overnight,
    IReadOnlyList<ReferenceBooking> Bookings);
