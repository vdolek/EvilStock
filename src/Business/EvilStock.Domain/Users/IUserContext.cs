namespace EvilBrains.EvilStock.Domain.Users;

/// <summary>
/// The user whose data a request or a background step reads and writes.
/// </summary>
public interface IUserContext
{
    /// <summary>
    /// Throws when there is no user.
    /// </summary>
    public Guid UserId { get; }

    /// <summary>
    /// Null for the sign-in endpoint, a health probe or a background step outside <see cref="Enter"/>.
    /// </summary>
    public Guid? UserIdOrDefault { get; }

    /// <summary>
    /// Acts as the user until disposed, then restores the previous one.
    /// </summary>
    public IDisposable Enter(Guid userId);
}
