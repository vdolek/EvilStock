using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Trading212;

public sealed record Trading212EventSave
{
    /// <summary>
    /// The downloaded items the event stands for.
    /// </summary>
    public required IReadOnlyList<string> SourceKeys { get; init; }

    public required CorporateEventKind Kind { get; init; }

    public Guid? FromAssetId { get; init; }

    public string? ToTitle { get; init; }

    /// <summary>
    /// The pieces a merger takes away.
    /// </summary>
    public decimal? FromQuantity { get; init; }

    public decimal? ToQuantity { get; init; }

    /// <summary>
    /// The share of the cost that passes to the new title of a spin-off, in percent.
    /// </summary>
    public decimal? CostPercent { get; init; }

    /// <summary>
    /// The cash a merger pays, in the currency of the account's cash.
    /// </summary>
    public decimal? Cash { get; init; }

    public required bool KeepsAcquisitionDay { get; init; }
}
