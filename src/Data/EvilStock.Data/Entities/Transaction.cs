using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// One event in one portfolio on one day in Prague. A transfer in names the transfer out it pairs with.
/// </summary>
[Index(nameof(PortfolioId), nameof(DedupeKey), IsUnique = true)]
[Index(nameof(TransferOutTransactionId), IsUnique = true)]
public sealed record Transaction : IUserEntity
{
    public const int DedupeKeyMaxLength = 80;

    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public Guid PortfolioId { get; init; }

    public Portfolio? Portfolio { get; init; }

    public DateOnly Day { get; init; }

    public TransactionKind Kind { get; init; }

    [MaxLength(200)]
    public string? Note { get; init; }

    /// <summary>
    /// What the source identifies the transaction by, so its second delivery adds nothing.
    /// </summary>
    [MaxLength(DedupeKeyMaxLength)]
    public string? DedupeKey { get; init; }

    public Guid? TransferOutTransactionId { get; init; }

    /// <summary>
    /// The user took the unpaired transfer for a deposit or a withdrawal; it counts as before and is not reported.
    /// </summary>
    public bool Confirmed { get; init; }

    public Transaction? TransferOutTransaction { get; init; }

    /// <summary>
    /// The asset a dividend or a return of capital comes from.
    /// </summary>
    public Guid? SubjectAssetId { get; init; }

    public Asset? SubjectAsset { get; init; }

    /// <summary>
    /// What the platform charged for a buy or a sale, in the currency of its cash entry.
    /// </summary>
    public decimal? Fee { get; init; }

    /// <summary>
    /// What a dividend paid before the tax withheld at source, in <c>GrossAsset</c>; zero for a correction of the tax.
    /// </summary>
    public decimal? GrossAmount { get; init; }

    /// <summary>
    /// The currency of <c>GrossAmount</c>.
    /// </summary>
    public Guid? GrossAssetId { get; init; }

    public Asset? GrossAsset { get; init; }

    /// <summary>
    /// The row of the file the transaction was imported from.
    /// </summary>
    public Guid? RawRecordId { get; init; }

    public RawRecord? RawRecord { get; init; }

    /// <summary>
    /// The spin-off or merger a split belongs to.
    /// </summary>
    public Guid? CorporateEventId { get; init; }

    public CorporateEvent? CorporateEvent { get; init; }

    public ICollection<Entry> Entries { get; init; } = [];

    public DateTime Created { get; init; }
}
