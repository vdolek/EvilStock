using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.StaticAssets;

namespace EvilBrains.EvilStock.Host;

internal static class PageFallback
{
    /// <summary>
    /// Moves the endpoints of <c>index.html</c>, one for each compression, to every path that names no file and no other
    /// endpoint takes. A fallback to the file itself would send it uncompressed and without <c>Cache-Control</c>.
    /// </summary>
    public static StaticAssetsEndpointConventionBuilder AnswerPagesWithIndexHtml(this StaticAssetsEndpointConventionBuilder assets)
    {
        assets.Add(static builder =>
        {
            if (builder is not RouteEndpointBuilder route || !string.Equals(route.RoutePattern.RawText, "index.html", StringComparison.Ordinal))
                return;

            route.RoutePattern = RoutePatternFactory.Parse("{*path:nonfile}");
            route.Order = int.MaxValue;
        });

        return assets;
    }
}
