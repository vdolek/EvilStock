namespace EvilBrains.EvilStock.Business.Wallets;

internal sealed class WalletSpacingHandler(WalletRequestSpacing spacing) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await spacing.Wait(request.RequestUri!.Host, cancellationToken);

        return await base.SendAsync(request, cancellationToken);
    }
}
