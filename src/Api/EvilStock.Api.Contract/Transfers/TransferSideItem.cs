using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Transfers;

/// <summary>
/// The portfolio on one side of a transfer.
/// </summary>
public sealed record TransferSideItem
{
    public required string Portfolio { get; init; }

    public required string Account { get; init; }

    public required Platform Platform { get; init; }
}
