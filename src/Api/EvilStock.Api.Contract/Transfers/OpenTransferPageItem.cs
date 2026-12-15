using EvilBrains.EvilStock.Api.Contract.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Transfers;

/// <summary>
/// One page of the transfers without their other side the user has not decided about, newest first.
/// </summary>
public sealed record OpenTransferPageItem
{
    public required IReadOnlyList<OpenTransferItem> Items { get; init; }

    /// <summary>
    /// The transfers on all pages.
    /// </summary>
    public required int Total { get; init; }
}
