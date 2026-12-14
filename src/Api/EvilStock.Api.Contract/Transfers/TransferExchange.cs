namespace EvilBrains.EvilStock.Api.Contract.Transfers;

/// <summary>
/// The transfer in of another coin that the transfer out was exchanged for.
/// </summary>
public sealed record TransferExchange
{
    public required Guid TransferInId { get; init; }
}
