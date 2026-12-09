using System.Net;

namespace EvilBrains.EvilStock.Tests.Trading212;

/// <summary>
/// Answers the queued responses in order and keeps every request.
/// </summary>
internal sealed class FakeHandler : HttpMessageHandler
{
    public Queue<HttpResponseMessage> Responses { get; } = [];

    public List<HttpRequestMessage> Requests { get; } = [];

    public static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
    {
        return new HttpResponseMessage(status) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await Task.CompletedTask;

        this.Requests.Add(request);

        return this.Responses.Dequeue();
    }
}
