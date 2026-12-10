namespace EvilBrains.EvilStock.Business.Revolut;

public interface IRevolutImportService
{
    /// <summary>
    /// Adds the rows no earlier upload brought into the account's one portfolio, with the coins and currencies they
    /// name.
    /// </summary>
    public Task<RevolutImportResult> ImportRevolut(Guid accountId, Stream content, CancellationToken token);
}
