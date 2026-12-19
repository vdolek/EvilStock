namespace EvilBrains.EvilStock.Business.Wallets;

internal interface IWalletRequestSpacing
{
    public Task Wait(string host, CancellationToken token);
}
