namespace EvilBrains.EvilStock.Data.Entities;

/// <summary>
/// A row only its user reads and writes.
/// </summary>
public interface IUserEntity
{
    /// <summary>
    /// Stamped by <c>UserWriteInterceptor</c>; a preset value is checked, not trusted.
    /// </summary>
    public Guid UserId { get; }
}
