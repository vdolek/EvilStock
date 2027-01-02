using System.Text.Json;

namespace EvilBrains.EvilStock.Business.Prices;

internal static class SourceFailures
{
    /// <summary>
    /// The HTTP status the source answered with, where it answered one.
    /// </summary>
    public static int? HttpStatus(Exception exception)
    {
        return exception is HttpRequestException { StatusCode: { } status } ? (int)status : null;
    }

    /// <summary>
    /// Whether the exception is an unreachable or slow source, or an answer of another shape; a null item of a list
    /// passes deserialization.
    /// </summary>
    public static bool Is(Exception exception)
    {
        return exception is HttpRequestException
            or TaskCanceledException { InnerException: TimeoutException }
            or JsonException
            or KeyNotFoundException
            or InvalidOperationException
            or FormatException
            or IndexOutOfRangeException
            or ArgumentException
            or OverflowException
            or NullReferenceException;
    }
}
