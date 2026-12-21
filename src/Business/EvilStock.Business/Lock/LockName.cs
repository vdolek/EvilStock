namespace EvilBrains.EvilStock.Business.Lock;

/// <summary>
/// What a lock guards; each value is a lock of its own.
/// </summary>
internal enum LockName
{
    UserSeed,

    PriceDownload,

    PortuImport,

    Trading212Download,

    CryptoImport,

    ShareEntry,

    WalletDownload,

    /// <summary>
    /// The save of a Trading 212 download, which adds assets every user shares.
    /// </summary>
    Trading212Save,
}
