using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// One download or upload from one source.
/// </summary>
// The first is for the last run of a source, which every page asks for; the second keeps the index of the user.
[Index(nameof(UserId), nameof(Source), nameof(Started), nameof(Id), IsDescending = [false, false, true, true])]
[Index(nameof(UserId))]
public sealed record ImportRun : IUserEntity
{
    public const int ErrorMaxLength = 2000;

    public const int WarningsMaxLength = 4000;

    [Key]
    public Guid Id { get; init; }

    /// <summary>
    /// The order in which the database stored the runs; an upload stores its run under the import lock.
    /// </summary>
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public long Sequence { get; init; }

    public Guid UserId { get; init; }

    public DataSource Source { get; init; }

    /// <summary>
    /// The account the run brought transactions into; a price download has none.
    /// </summary>
    public Guid? AccountId { get; init; }

    public Account? Account { get; init; }

    public DateTime Started { get; init; }

    public DateTime Finished { get; init; }

    public ImportOutcome Outcome { get; init; }

    public int NewRows { get; init; }

    /// <summary>
    /// What stopped the run.
    /// </summary>
    [MaxLength(ErrorMaxLength)]
    public string? Error { get; init; }

    /// <summary>
    /// The HTTP status a source answered a failed run with, where it answered one.
    /// </summary>
    public int? HttpStatus { get; init; }

    /// <summary>
    /// One warning a line.
    /// </summary>
    [MaxLength(WarningsMaxLength)]
    public string? Warnings { get; init; }

    /// <summary>
    /// When the user took the upload back; its transactions are gone.
    /// </summary>
    public DateTime? Deleted { get; init; }
}
