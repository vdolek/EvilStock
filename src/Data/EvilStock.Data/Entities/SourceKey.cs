using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.SourceKeys;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// The key of a source, encrypted with the key of the deployment.
/// </summary>
public sealed record SourceKey
{
    [Key]
    public KeySource Source { get; init; }

    /// <summary>
    /// The nonce, the tag and the ciphertext of AES-GCM.
    /// </summary>
    public required byte[] Secret { get; init; }

    [MaxLength(SourceKeyFormat.HintLength)]
    public required string Hint { get; init; }

    public required DateTime Saved { get; init; }
}
