using EvilBrains.EvilStock.Api.Contract.SourceKeys;
using EvilBrains.EvilStock.Domain.SourceKeys;

namespace EvilBrains.EvilStock.Business.SourceKeys;

public interface ISourceKeyService
{
    public Task<SourceKeyListItem> ListSourceKeys(CancellationToken token);

    /// <summary>
    /// Saves the key once Trading 212 accepts it, in place of the one saved, and asks for a download.
    /// </summary>
    public Task<SourceKeySaveOutcome> SaveTrading212Key(Trading212KeySave request, CancellationToken token);

    /// <summary>
    /// Saves the key once NodeReal accepts it, in place of the one saved.
    /// </summary>
    public Task<SourceKeySaveOutcome> SaveNodeRealKey(NodeRealKeySave request, CancellationToken token);

    /// <summary>
    /// Asks the source whether it accepts the saved key.
    /// </summary>
    public Task<SourceKeyCheckOutcome> CheckSourceKey(KeySource source, CancellationToken token);

    /// <summary>
    /// Deletes the saved key, which stops the downloads that need it; the downloaded data stay.
    /// </summary>
    public Task<SourceKeyDeleteOutcome> DeleteSourceKey(KeySource source, CancellationToken token);
}
