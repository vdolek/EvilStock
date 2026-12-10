namespace EvilBrains.EvilStock.Business.AnyCoin;

public interface IAnyCoinImportService
{
    /// <summary>
    /// Stores the purchases no earlier upload brought to the Trezor account and pairs the waiting ones with their
    /// arrivals.
    /// </summary>
    public Task<AnyCoinImportResult> ImportAnyCoin(Guid accountId, Stream content, CancellationToken token);
}
