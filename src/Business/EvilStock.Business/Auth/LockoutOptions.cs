using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilStock.Business.Auth;

public sealed record LockoutOptions
{
    [Range(1, 100)]
    public required int MaxFailedAttempts { get; init; }

    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public required TimeSpan Duration { get; init; }

    /// <summary>
    /// Failures from every client together that lock the e-mail for every client.
    /// </summary>
    [Range(1, 100_000)]
    public required int MaxFailedAttemptsPerEmail { get; init; }

    [Range(typeof(TimeSpan), "00:00:01", "1.00:00:00")]
    public required TimeSpan EmailDuration { get; init; }
}
