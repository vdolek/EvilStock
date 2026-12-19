namespace EvilBrains.EvilStock.Business.Auth;

public sealed record ClientInfo
{
    public string? IpAddress { get; init; }

    public string? UserAgent { get; init; }

    /// <summary>
    /// The token of the known device the browser presents, if any.
    /// </summary>
    public string? KnownDevice { get; init; }

    /// <summary>
    /// The client the lockout counts failed passwords of; see <see cref="ClientPartition"/>.
    /// </summary>
    public string Partition => ClientPartition.Of(this.IpAddress);
}
