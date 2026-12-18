using System.Diagnostics;

namespace EvilBrains.EvilStock.Business.Tracing;

/// <summary>
/// The spans of our own code: a run on the background starts its trace, one inside a request joins it.
/// </summary>
public static class Spans
{
    public const string SourceName = "EvilBrains.EvilStock";

    public static readonly ActivitySource Source = new(SourceName);

    /// <summary>
    /// Marks the span failed and records the exception on it.
    /// </summary>
    public static void Fail(Activity? span, Exception exception)
    {
        span?.AddException(exception);
        span?.SetStatus(ActivityStatusCode.Error, exception.Message);
    }
}
