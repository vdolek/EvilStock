using EvilBrains.EvilStock.Api.Contract.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Transfers;

/// <summary>
/// One page of the transfers the user decided about, an exchange once by its transfer out, newest first.
/// </summary>
public sealed record ConfirmedTransferPageItem
{
    public required IReadOnlyList<ConfirmedTransferItem> Items { get; init; }

    /// <summary>
    /// The transfers on all pages.
    /// </summary>
    public required int Total { get; init; }
}
