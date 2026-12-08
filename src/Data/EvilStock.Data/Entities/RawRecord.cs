using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A row of an uploaded file as it came, keyed by its column names.
/// </summary>
public sealed record RawRecord
{
    [Key]
    public Guid Id { get; init; }

    public Guid ImportRunId { get; init; }

    public ImportRun? ImportRun { get; init; }

    /// <summary>
    /// The line of the file; the header is line 1.
    /// </summary>
    public int Line { get; init; }

    [Column(TypeName = "jsonb")]
    public required string Content { get; init; }
}
