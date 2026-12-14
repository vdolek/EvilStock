namespace EvilBrains.EvilStock.Business.Trezor;

public interface ITrezorImportService
{
    /// <summary>
    /// Adds the transactions no earlier upload brought into the account's coin portfolios, all files or none, and pairs
    /// the coin transfers.
    /// </summary>
    public Task<TrezorImportResult> ImportTrezor(Guid accountId, IReadOnlyList<TrezorFile> files, CancellationToken token);
}
