namespace EvilBrains.EvilStock.Api.Contract.Sources;

/// <summary>
/// A page of Import with its own source of data.
/// </summary>
public enum ImportPage
{
    Portu = 1,

    Trading212 = 2,

    Revolut = 3,

    Trezor = 4,

    EmployeeShares = 5,

    Prices = 6,
}
