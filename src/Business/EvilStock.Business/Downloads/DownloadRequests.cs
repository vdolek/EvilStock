namespace EvilBrains.EvilStock.Business.Downloads;

/// <summary>
/// The users who asked for a download since the last wait.
/// </summary>
internal sealed record DownloadRequests(bool Everyone, IReadOnlySet<Guid> Users)
{
    public static readonly DownloadRequests None = new(Everyone: false, new HashSet<Guid>());

    public bool Any => this.Everyone || this.Users.Count > 0;

    /// <summary>
    /// Whether the user's download was asked for; <see langword="null"/> is a download of no user, asked for by anyone.
    /// </summary>
    public bool Includes(Guid? userId)
    {
        return userId is { } id ? this.Everyone || this.Users.Contains(id) : this.Any;
    }
}
