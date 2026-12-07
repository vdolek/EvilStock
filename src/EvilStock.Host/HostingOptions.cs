namespace EvilBrains.EvilStock.Host;

internal sealed record HostingOptions
{
    public const string Section = "EvilBrains:EvilStock:Hosting";

    public bool BehindReverseProxy { get; init; }

    public IReadOnlyList<string> KnownProxyNetworks { get; init; } = [];

    public bool HttpsRedirection { get; init; } = true;
}
