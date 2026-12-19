using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// Priced in <see cref="QuoteAssetId"/>; the koruna has none and its price is always one.
/// </summary>
[Index(nameof(Kind), nameof(Symbol), IsUnique = true)]
public sealed record Asset
{
    public const int SymbolMaxLength = 32;

    public static readonly Guid CzkId = new(0x019b0000, 0x0000, 0x7000, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01);

    public static readonly Guid EurId = new(0x019b0000, 0x0000, 0x7000, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x02);

    public static readonly Guid UsdId = new(0x019b0000, 0x0000, 0x7000, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03);

    [Key]
    public Guid Id { get; init; }

    public AssetKind Kind { get; init; }

    [MaxLength(SymbolMaxLength)]
    public required string Symbol { get; init; }

    [MaxLength(12)]
    public string? Isin { get; init; }

    /// <summary>
    /// The symbol shown instead of <see cref="Symbol"/> where the source keys the asset by its own code: the exchange's,
    /// else that code.
    /// </summary>
    [MaxLength(SymbolMaxLength)]
    public string? ShownSymbol { get; init; }

    /// <summary>
    /// The name the price source gives the asset.
    /// </summary>
    [MaxLength(AssetNames.MaxLength)]
    public string? Name { get; init; }

    /// <summary>
    /// The exchange the price source quotes a stock of an employee shares account on.
    /// </summary>
    [MaxLength(AssetNames.MaxLength)]
    public string? Exchange { get; init; }

    public Guid? QuoteAssetId { get; init; }

    public Asset? QuoteAsset { get; init; }

    public PriceSource PriceSource { get; init; }

    /// <summary>
    /// The symbol the price source knows the asset by.
    /// </summary>
    [MaxLength(SymbolMaxLength)]
    public string? PriceSymbol { get; init; }

    public DateTime Created { get; init; }
}
