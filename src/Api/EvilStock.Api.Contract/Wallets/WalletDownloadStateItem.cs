using EvilBrains.EvilStock.Api.Contract.ImportRuns;

namespace EvilBrains.EvilStock.Api.Contract.Wallets;

public sealed record WalletDownloadStateItem
{
    /// <summary>
    /// The addresses of every Trezor account; without one there is no download.
    /// </summary>
    public required int Addresses { get; init; }

    /// <summary>
    /// The networks those addresses belong to.
    /// </summary>
    public required int Networks { get; init; }

    /// <summary>
    /// The newest download of any Trezor account.
    /// </summary>
    public ImportRunItem? LastRun { get; init; }

    /// <summary>
    /// The start of the last download plus the interval; none before the first download or without an address.
    /// </summary>
    public DateTime? NextDownload { get; init; }

    /// <summary>
    /// Whether this instance is downloading or about to start a download asked for.
    /// </summary>
    public required bool Running { get; init; }
}
