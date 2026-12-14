namespace EvilBrains.EvilStock.Business.Wallets;

public enum WalletAddressFailure
{
    AccountNotFound = 0,

    NotTrezorAccount = 1,

    AddressNotFound = 2,

    /// <summary>
    /// The text is no address of the network.
    /// </summary>
    InvalidAddress = 3,

    /// <summary>
    /// The address of the network is entered already, in this or another account.
    /// </summary>
    DuplicateAddress = 4,
}
