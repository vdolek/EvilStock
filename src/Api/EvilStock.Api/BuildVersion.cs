using System.Reflection;
using EvilBrains.EvilStock.Api.Contract.Hosting;

namespace EvilBrains.EvilStock.Api;

/// <summary>
/// The version the build wrote into this assembly.
/// </summary>
internal static class BuildVersion
{
    public static VersionItem Current { get; } = Read(typeof(BuildVersion).Assembly);

    private static VersionItem Read(Assembly assembly)
    {
        // The SDK joins the version and the commit with a plus.
        var version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+', 2);

        return new VersionItem
        {
            Version = version[0],
            Commit = version.ElementAtOrDefault(1),
            CommittedAt = ReadDate(assembly, nameof(VersionItem.CommittedAt)),
            BuiltAt = ReadDate(assembly, nameof(VersionItem.BuiltAt)),
        };
    }

    private static DateTime? ReadDate(Assembly assembly, string key)
    {
        var metadata = assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .SingleOrDefault(item => string.Equals(item.Key, key, StringComparison.Ordinal));

        return metadata is null ? null : DateTime.Parse(metadata.Value!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
    }
}
