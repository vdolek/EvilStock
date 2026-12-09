namespace EvilBrains.EvilStock.Data.Locks;

/// <summary>
/// What a lock guards; each value is a lock of its own.
/// </summary>
public enum LockName
{
    UserSeed = 1,

    PriceDownload = 2,

    PortuImport = 3,
}
