using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// The change of one asset's quantity by a transaction.
/// </summary>
public sealed record Entry : IUserEntity
{
    [Key]
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public Guid TransactionId { get; init; }

    public Transaction? Transaction { get; init; }

    public Guid AssetId { get; init; }

    public Asset? Asset { get; init; }

    public decimal Quantity { get; init; }
}
