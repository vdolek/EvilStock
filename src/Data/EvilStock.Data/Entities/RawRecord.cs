using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A row of an uploaded file as it came, keyed by its column names.
/// </summary>
public sealed record RawRecord : IUserEntity
{
    public const int UnstoredWarningMaxLength = 500;

    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public Guid ImportRunId { get; init; }

    public ImportRun? ImportRun { get; init; }

    /// <summary>
    /// The line of the file; the header is line 1.
    /// </summary>
    public int Line { get; init; }

    [Column(TypeName = "jsonb")]
    public required string Content { get; init; }

    /// <summary>
    /// The key of a downloaded item the application does not store, by which a later download knows it.
    /// </summary>
    [MaxLength(Transaction.DedupeKeyMaxLength)]
    public string? SourceKey { get; init; }

    /// <summary>
    /// Why the item is not stored; every later download of its account repeats it.
    /// </summary>
    [MaxLength(UnstoredWarningMaxLength)]
    public string? UnstoredWarning { get; init; }
}
