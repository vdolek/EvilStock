namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A row of one user, or with no user a row every user reads.
/// </summary>
public interface ISharedOrUserEntity
{
    /// <summary>
    /// Written as set; <c>UserWriteInterceptor</c> checks a value against the current user.
    /// </summary>
    public Guid? UserId { get; }
}
