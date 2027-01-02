using EvilBrains.EvilStock.Api.Contract.Trading212;

namespace EvilBrains.EvilStock.Business.Trading212;

public interface ITrading212EventService
{
    public Task<Trading212EventsItem> ListTrading212Events(CancellationToken token);

    /// <summary>
    /// Enters a waiting event, or enters the event <paramref name="eventId"/> again.
    /// </summary>
    public Task<Trading212EventFailure?> SaveTrading212Event(Guid? eventId, Trading212EventSave entry, CancellationToken token);

    /// <summary>
    /// Takes the event's transactions back; it waits again.
    /// </summary>
    public Task<Trading212EventFailure?> DeleteTrading212Event(Guid eventId, CancellationToken token);
}
