namespace EvilBrains.EvilStock.Business.Portu;

public interface IPortuImportService
{
    /// <summary>
    /// Adds the rows no earlier upload brought, with the portfolios and assets they name, and pairs the transfers of
    /// every Portu account. A file that lacks rows stored from its days changes nothing and asks for confirmation unless
    /// <paramref name="acceptMissing"/>.
    /// </summary>
    public Task<PortuImportResult> ImportPortu(Guid accountId, Stream content, bool acceptMissing, CancellationToken token);
}
