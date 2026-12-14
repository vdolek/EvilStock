namespace EvilBrains.EvilStock.Domain.Investments;

public enum DataSource
{
    Cnb = 1,

    Yahoo = 2,

    Portu = 3,

    Trading212 = 4,

    Revolut = 5,

    Trezor = 6,

    AnyCoin = 7,

    /// <summary>
    /// The transactions of a Trezor account read from its public addresses.
    /// </summary>
    Blockchain = 8,
}
