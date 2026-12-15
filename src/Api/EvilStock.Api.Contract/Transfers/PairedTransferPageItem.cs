namespace EvilBrains.EvilStock.Api.Contract.Transfers;

/// <summary>
/// One page of the transfers paired by the application, newest first.
/// </summary>
public sealed record PairedTransferPageItem
{
    public required IReadOnlyList<PairedTransferItem> Items { get; init; }

    /// <summary>
    /// The transfers on all pages.
    /// </summary>
    public required int Total { get; init; }
}
