using EvilBrains.EvilStock.Business.Settings;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Projections;
using EvilBrains.EvilStock.Domain.Settings;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Settings;

public class UserSettingStoreTests
{
    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("user_setting_store");
    }

    [Test]
    public async Task EachUserReadsTheirOwnValueAndTheDefaultWithoutOne()
    {
        var (first, second, third) = await this.AddUsers();

        await this.Run(first, static async (store, token) => await store.Write(UserSettingKeys.Privacy, PrivacyMode.Blur, token));
        await this.Run(second, static async (store, token) => await store.Write(UserSettingKeys.Privacy, PrivacyMode.Sample, token));
        await this.Run(first, static async (store, token) => await store.Write(UserSettingKeys.Privacy, PrivacyMode.Off, token));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.Read(first), Is.EqualTo(PrivacyMode.Off), "a later write replaces the value");
            Assert.That(await this.Read(second), Is.EqualTo(PrivacyMode.Sample), "another user's write leaves the value");
            Assert.That(await this.Read(third), Is.EqualTo(UserSettingKeys.Privacy.Default));
            Assert.That(await this.Find(third), Is.Null, "a value never saved is told apart from the default");
        }
    }

    [TestCase("\"Unknown\"")]
    [TestCase("7")]
    [TestCase("1", TestName = "A mode by its number reads as the default")]
    [TestCase("{\"mode\":\"Blur\"}")]
    public async Task AValueTheKeyDoesNotAcceptReadsAsTheDefault(string stored)
    {
        var (user, _, _) = await this.AddUsers();

        await using (var context = TestDatabase.CreateContext(this.connectionString, user))
        {
            context.UserSettings.Add(new UserSetting { Name = UserSettingKeys.Privacy.Name, Value = stored });
            await context.SaveChangesAsync();
        }

        Assert.That(await this.Read(user), Is.EqualTo(UserSettingKeys.Privacy.Default));
    }

    [Test]
    public async Task AResetForgetsOnlyTheUsersValue()
    {
        var (first, second, _) = await this.AddUsers();

        await this.Run(first, static async (store, token) => await store.Write(UserSettingKeys.Privacy, PrivacyMode.Blur, token));
        await this.Run(second, static async (store, token) => await store.Write(UserSettingKeys.Privacy, PrivacyMode.Blur, token));
        await this.Run(first, static async (store, token) => await store.Reset(UserSettingKeys.Privacy, token));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.Read(first), Is.EqualTo(UserSettingKeys.Privacy.Default));
            Assert.That(await this.Read(second), Is.EqualTo(PrivacyMode.Blur));
        }
    }

    [Test]
    public async Task TheProjectionAssumptionsComeBackAsSaved()
    {
        var (user, _, _) = await this.AddUsers();
        var assumptions = ProjectionAssumptions.Default with { Crypto = new KindAssumption(-0.05, 1.2), PriorMonths = 36 };

        await this.Run(user, async (store, token) => await store.Write(UserSettingKeys.Projection, assumptions, token));

        await using var context = TestDatabase.CreateContext(this.connectionString, user);
        var read = await new UserSettingStore(context, user, NullLogger<UserSettingStore>.Instance).Read(UserSettingKeys.Projection, CancellationToken.None);

        Assert.That(read, Is.EqualTo(assumptions));
    }

    [Test]
    public async Task ProjectionAssumptionsWithoutAKindReadAsTheDefault()
    {
        var (user, _, _) = await this.AddUsers();

        await using (var context = TestDatabase.CreateContext(this.connectionString, user))
        {
            context.UserSettings.Add(new UserSetting
            {
                Name = UserSettingKeys.Projection.Name,
                Value = """{"fund":{"annualReturn":0.07,"annualVolatility":0.16},"priorMonths":120}""",
            });
            await context.SaveChangesAsync();
        }

        await using var check = TestDatabase.CreateContext(this.connectionString, user);
        var read = await new UserSettingStore(check, user, NullLogger<UserSettingStore>.Instance).Read(UserSettingKeys.Projection, CancellationToken.None);

        Assert.That(read, Is.EqualTo(ProjectionAssumptions.Default));
    }

    private async Task<PrivacyMode> Read(TestUserContext user)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString, user);

        return await new UserSettingStore(context, user, NullLogger<UserSettingStore>.Instance).Read(UserSettingKeys.Privacy, CancellationToken.None);
    }

    private async Task<SavedSetting<PrivacyMode>?> Find(TestUserContext user)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString, user);

        return await new UserSettingStore(context, user, NullLogger<UserSettingStore>.Instance).Find(UserSettingKeys.Privacy, CancellationToken.None);
    }

    private async Task Run(TestUserContext user, Func<UserSettingStore, CancellationToken, Task> action)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString, user);

        await action(new UserSettingStore(context, user, NullLogger<UserSettingStore>.Instance), CancellationToken.None);
    }

    private async Task<(TestUserContext First, TestUserContext Second, TestUserContext Third)> AddUsers()
    {
        TestUserContext[] users = [new(Guid.CreateVersion7()), new(Guid.CreateVersion7()), new(Guid.CreateVersion7())];

        foreach (var user in users)
            await TestDatabase.AddUser(this.connectionString, user.UserId, $"{user.UserId:N}@example.com");

        return (users[0], users[1], users[2]);
    }
}
