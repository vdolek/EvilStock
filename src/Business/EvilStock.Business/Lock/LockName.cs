namespace EvilBrains.EvilStock.Business.Lock;

/// <summary>
/// What a lock guards; each value is a lock of its own.
/// </summary>
internal enum LockName
{
    UserSeed = 1,

    PriceDownload = 2,

    PortuImport = 3,

    Trading212Download = 4,

    RevolutImport = 5,
}
