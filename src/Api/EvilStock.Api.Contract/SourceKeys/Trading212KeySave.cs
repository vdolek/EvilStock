using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.SourceKeys;

namespace EvilBrains.EvilStock.Api.Contract.SourceKeys;

public sealed record Trading212KeySave
{
    [Required]
    [StringLength(SourceKeyFormat.MaxLength)]
    public required string ApiKey { get; init; }

    [Required]
    [StringLength(SourceKeyFormat.MaxLength)]
    public required string ApiSecret { get; init; }

    /// <summary>
    /// The name alone; the key stays out of a log.
    /// </summary>
    public override string ToString()
    {
        return nameof(Trading212KeySave);
    }
}
