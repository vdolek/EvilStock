using EvilBrains.EvilStock.Api.Contract.Wallets;

namespace EvilBrains.EvilStock.Business.Wallets;

public readonly union WalletAddressResult(WalletAddressItem, WalletAddressFailure);
