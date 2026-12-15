using EvilBrains.EvilStock.Business.SourceKeys;

namespace EvilBrains.EvilStock.Tests.SourceKeys;

internal static class EncryptionKeys
{
    /// <summary>
    /// A key of the deployment, every byte the given one.
    /// </summary>
    public static string Of(byte fill)
    {
        return Convert.ToBase64String(Enumerable.Repeat(fill, SourceKeyOptions.KeyBytes).ToArray());
    }
}
