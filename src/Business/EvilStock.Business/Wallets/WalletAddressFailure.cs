namespace EvilBrains.EvilStock.Business.Wallets;

public enum WalletAddressFailure
{
    AccountNotFound,

    NotTrezorAccount,

    AddressNotFound,

    /// <summary>
    /// The text is no address of the network.
    /// </summary>
    InvalidAddress,

    /// <summary>
    /// The address of the network is entered already, in this or another account.
    /// </summary>
    DuplicateAddress,
}
