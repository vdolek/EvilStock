using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// One download or upload from one source.
/// </summary>
public sealed record ImportRun
{
    public const int ErrorMaxLength = 2000;

    public const int WarningsMaxLength = 4000;

    [Key]
    public Guid Id { get; init; }

    public DataSource Source { get; init; }

    /// <summary>
    /// The account a file was uploaded to.
    /// </summary>
    public Guid? AccountId { get; init; }

    public Account? Account { get; init; }

    public DateTime Started { get; init; }

    public DateTime Finished { get; init; }

    public ImportOutcome Outcome { get; init; }

    public int NewRows { get; init; }

    [MaxLength(ErrorMaxLength)]
    public string? Error { get; init; }

    /// <summary>
    /// One warning a line.
    /// </summary>
    [MaxLength(WarningsMaxLength)]
    public string? Warnings { get; init; }
}
