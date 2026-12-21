using EvilBrains.EvilStock.Domain.Users;

namespace EvilBrains.EvilStock.Data.Migrations;

/// <summary>
/// The design-time model, built without a user.
/// </summary>
public sealed class NoUserContext : IUserContext
{
    public Guid UserId => throw new InvalidOperationException("The design-time context has no user.");

    public Guid? UserIdOrDefault => null;

    public IDisposable Enter(Guid userId)
    {
        throw new InvalidOperationException("The design-time context has no user.");
    }
}
