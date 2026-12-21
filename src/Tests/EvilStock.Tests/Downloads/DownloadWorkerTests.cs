using EvilBrains.EvilStock.Business.Downloads;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Domain.Users;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Downloads;

public class DownloadWorkerTests
{
    [Test]
    public async Task ADownloadPerUserRunsAsEveryUserEvenAfterOneFails()
    {
        var connectionString = await TestDatabase.CreateMigratedDatabase("download_worker");
        var second = Guid.CreateVersion7();

        await TestDatabase.AddUser(connectionString, second, "second@example.com");

        var services = new ServiceCollection();

        services.AddScoped<IUserContext>(static _ => new TestUserContext());
        services.AddScoped(provider => TestDatabase.CreateContext(connectionString, provider.GetRequiredService<IUserContext>()));

        await using var provider = services.BuildServiceProvider();
        var signal = new PriceDownloadSignal();
        var worker = new RecordingWorker(provider.GetRequiredService<IServiceScopeFactory>(), signal);

        signal.Request(userId: null);
        await worker.StartAsync(CancellationToken.None);
        await worker.Done.Task.WaitAsync(TimeSpan.FromSeconds(30));
        await worker.StopAsync(CancellationToken.None);

        Assert.That(worker.Seen, Is.EqualTo(new Guid?[] { TestUserContext.DefaultUserId, second }), "each user's run enters that user, and a failure skips no one");
    }

    private sealed class RecordingWorker(IServiceScopeFactory scopes, PriceDownloadSignal signal)
        : DownloadWorker<IUserContext>(scopes, signal, TimeProvider.System, NullLogger.Instance)
    {
        public List<Guid?> Seen { get; } = [];

        public TaskCompletionSource Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override bool PerUser => true;

        protected override TimeSpan FailureDelay => TimeSpan.Zero;

        protected override async Task Download(IUserContext downloads, bool requested, CancellationToken token)
        {
            await Task.Yield();

            this.Seen.Add(downloads.UserIdOrDefault);

            if (this.Seen.Count == 1)
                throw new InvalidOperationException("The first user's download fails.");

            this.Done.TrySetResult();
        }
    }
}
