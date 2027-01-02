using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A spin-off or a merger the user entered for an account, as entered; its transactions carry the effect.
/// </summary>
public sealed record CorporateEvent : IUserEntity
{
    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public Guid AccountId { get; init; }

    public Account? Account { get; init; }

    public CorporateEventKind Kind { get; init; }

    public DateOnly Day { get; init; }

    /// <summary>
    /// The keys of the downloaded items the event stands for.
    /// </summary>
    public required string[] SourceKeys { get; init; }

    public Guid FromAssetId { get; init; }

    public Asset? FromAsset { get; init; }

    public Guid ToAssetId { get; init; }

    public Asset? ToAsset { get; init; }

    /// <summary>
    /// The pieces of the old asset a merger takes away; zero for a spin-off.
    /// </summary>
    public decimal FromQuantity { get; init; }

    public decimal ToQuantity { get; init; }

    /// <summary>
    /// The share of the cost that passes to the new asset, above zero and at most one.
    /// </summary>
    public decimal CostShare { get; init; }

    public decimal? Cash { get; init; }

    public bool KeepsAcquisitionDay { get; init; }

    public DateTime Created { get; init; }
}
