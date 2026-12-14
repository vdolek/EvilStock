using System.Net;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// Spaces the requests to a host and asks again, after the time it names or a growing pause of a few seconds, where it
/// answers that the requests come too fast; every attempt falls within the client's timeout.
/// </summary>
internal sealed class WalletSpacingHandler(WalletRequestSpacing spacing, TimeProvider clock) : DelegatingHandler
{
    private const int MaxRetries = 3;

    private static readonly TimeSpan MaxPause = TimeSpan.FromSeconds(5);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        for (var retry = 0; ; retry++)
        {
            await spacing.Wait(request.RequestUri!.Host, cancellationToken);

            var response = await base.SendAsync(request, cancellationToken);

            if (response.StatusCode != HttpStatusCode.TooManyRequests || retry == MaxRetries)
                return response;

            var pause = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(1 << retry);

            response.Dispose();
            await Task.Delay(pause < MaxPause ? pause : MaxPause, clock, cancellationToken);
        }
    }
}
