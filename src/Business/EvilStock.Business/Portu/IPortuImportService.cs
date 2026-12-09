namespace EvilBrains.EvilStock.Business.Portu;

public interface IPortuImportService
{
    /// <summary>
    /// Adds the rows no earlier upload brought, with the portfolios and assets they name, and pairs the transfers of
    /// every Portu account.
    /// </summary>
    public Task<PortuImportResult> ImportPortu(Guid accountId, Stream content, CancellationToken token);
}
