namespace EvilBrains.EvilStock.Domain.Investments;

public enum DataSource
{
    Cnb,

    Yahoo,

    Portu,

    Trading212,

    Revolut,

    Trezor,

    AnyCoin,

    /// <summary>
    /// The transactions of a Trezor account read from its public addresses.
    /// </summary>
    Blockchain,

    /// <summary>
    /// The consumer price index of the Czech Statistical Office.
    /// </summary>
    Csu,
}
