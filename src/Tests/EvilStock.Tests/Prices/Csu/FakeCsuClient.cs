using EvilBrains.EvilStock.Business.Prices.Csu;
using EvilBrains.EvilStock.Domain.Prices;

namespace EvilBrains.EvilStock.Tests.Prices.Csu;

internal sealed class FakeCsuClient : ICsuClient
{
    public List<DayClose> Changes { get; } = [];

    /// <summary>
    /// Thrown by every request where set.
    /// </summary>
    public Exception? Failure { get; set; }

    public async Task<IReadOnlyList<DayClose>> GetInflation(CancellationToken token)
    {
        await Task.CompletedTask;

        return this.Failure is null ? [.. this.Changes] : throw this.Failure;
    }
}
