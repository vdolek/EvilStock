using System.Diagnostics;
using OpenTelemetry.Trace;

namespace EvilBrains.EvilStock.Host;

/// <summary>
/// Keeps the server spans of <c>/api/**</c>, our own spans and what runs inside them; ASP.NET Core sets
/// <c>url.path</c> before sampling. A caller's own decision not to sample does not apply.
/// </summary>
internal sealed class TraceSampler : Sampler
{
    private readonly ParentBasedSampler inner = new(new AlwaysOnSampler(), remoteParentNotSampled: new AlwaysOnSampler());

    public override SamplingResult ShouldSample(in SamplingParameters samplingParameters)
    {
        // A query or call outside a request or a run, such as a background check whether a run is due.
        if (samplingParameters.ParentContext.TraceId == default && samplingParameters.Kind == ActivityKind.Client)
            return new SamplingResult(SamplingDecision.Drop);

        foreach (var tag in samplingParameters.Tags ?? [])
        {
            if (string.Equals(tag.Key, "url.path", StringComparison.Ordinal)
                && tag.Value is string path
                && !new PathString(path).StartsWithSegments(RequestLoggingMiddleware.ApiPath, StringComparison.OrdinalIgnoreCase))
            {
                return new SamplingResult(SamplingDecision.Drop);
            }
        }

        return this.inner.ShouldSample(samplingParameters);
    }
}
