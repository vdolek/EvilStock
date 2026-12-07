using EvilBrains.EvilStock.Api.HealthChecks;
using OpenTelemetry.Trace;

namespace EvilBrains.EvilStock.Host;

/// <summary>
/// Drops the probes' server spans; ASP.NET Core sets <c>url.path</c> before sampling.
/// </summary>
internal sealed class HealthCheckSampler : Sampler
{
    private readonly ParentBasedSampler inner = new(new AlwaysOnSampler());

    public override SamplingResult ShouldSample(in SamplingParameters samplingParameters)
    {
        foreach (var tag in samplingParameters.Tags ?? [])
        {
            if (string.Equals(tag.Key, "url.path", StringComparison.Ordinal)
                && tag.Value is string path
                && new PathString(path).StartsWithSegments(HealthCheckPaths.Prefix, StringComparison.OrdinalIgnoreCase))
            {
                return new SamplingResult(SamplingDecision.Drop);
            }
        }

        return this.inner.ShouldSample(samplingParameters);
    }
}
