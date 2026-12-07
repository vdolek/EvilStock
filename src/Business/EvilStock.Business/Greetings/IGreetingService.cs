using EvilBrains.EvilStock.Api.Contract.Greetings;

namespace EvilBrains.EvilStock.Business.Greetings;

public interface IGreetingService
{
    /// <summary>
    /// Newest first.
    /// </summary>
    public Task<IReadOnlyList<GreetingItem>> ListGreetings(CancellationToken token);

    public Task<GreetingCreateResult> CreateGreeting(GreetingCreate request, CancellationToken token);
}
