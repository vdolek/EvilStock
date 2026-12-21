using EvilBrains.EvilStock.Domain.Users;

namespace EvilBrains.EvilStock.Tests.Data;

/// <summary>
/// A fixed user, or none; <see cref="Enter"/> switches it like the host's context.
/// </summary>
internal sealed class TestUserContext(Guid? userId = null) : IUserContext
{
    /// <summary>
    /// The user <see cref="TestDatabase.CreateMigratedDatabase"/> stores and a context acts as by default.
    /// </summary>
    public static readonly Guid DefaultUserId = new(0x0b6f3f9c, 0x5d0e, 0x4c55, 0x9d, 0x7a, 0x3f, 0x3c, 0x2b, 0x1d, 0x0a, 0x01);

    public Guid UserId => this.UserIdOrDefault ?? throw new InvalidOperationException("There is no signed-in user.");

    public Guid? UserIdOrDefault { get; private set; } = userId;

    public static TestUserContext Default()
    {
        return new TestUserContext(DefaultUserId);
    }

    public IDisposable Enter(Guid userId)
    {
        var previous = this.UserIdOrDefault;
        this.UserIdOrDefault = userId;

        return new Exit(this, previous);
    }

    private sealed class Exit(TestUserContext context, Guid? previous) : IDisposable
    {
        public void Dispose()
        {
            context.UserIdOrDefault = previous;
        }
    }
}
