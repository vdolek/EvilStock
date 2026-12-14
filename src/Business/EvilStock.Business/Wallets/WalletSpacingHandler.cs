using System.Net;

namespace EvilBrains.EvilStock.Business.Wallets;

/// <summary>
/// Spaces the requests to a host and asks again, after the time it names or a growing pause of a few seconds, where it
/// answers that the requests come too fast or is briefly unavailable, or where the connection fails before the whole
/// answer arrives; every attempt falls within the client's timeout.
/// </summary>
internal sealed class WalletSpacingHandler(WalletRequestSpacing spacing, TimeProvider clock) : DelegatingHandler
{
    private const int MaxRetries = 3;

    // The wallet clients' response limit; the answer is read whole here so that a connection lost mid-answer is asked again.
    private const int MaxResponse = 10 * 1024 * 1024;

    private static readonly TimeSpan MaxPause = TimeSpan.FromSeconds(5);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        for (var retry = 0; ; retry++)
        {
            await spacing.Wait(request.RequestUri!.Host, cancellationToken);

            HttpResponseMessage response;

            try
            {
                response = await base.SendAsync(request, cancellationToken);
                await LoadWhole(response, cancellationToken);
            }
            catch (Exception exception) when (retry < MaxRetries && IsBrokenConnection(exception) && !cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(1 << retry), clock, cancellationToken);

                continue;
            }

            if (!IsTransient(response.StatusCode) || retry == MaxRetries)
                return response;

            var pause = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(1 << retry);

            response.Dispose();
            await Task.Delay(pause < MaxPause ? pause : MaxPause, clock, cancellationToken);
        }
    }

    private static async Task LoadWhole(HttpResponseMessage response, CancellationToken token)
    {
        try
        {
            await response.Content.LoadIntoBufferAsync(MaxResponse, token);
        }
        catch
        {
            response.Dispose();

            throw;
        }
    }

    private static bool IsBrokenConnection(Exception exception)
    {
        return exception is IOException
            or HttpRequestException { HttpRequestError: not HttpRequestError.ConfigurationLimitExceeded and not HttpRequestError.UserAuthenticationError };
    }

    private static bool IsTransient(HttpStatusCode status)
    {
        return status is HttpStatusCode.TooManyRequests or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;
    }
}
