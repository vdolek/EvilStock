using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// What one source of a price download brought, kept by asset so that a user sees only the assets they hold.
/// </summary>
internal sealed class PriceReport
{
    private readonly List<AssetWarning> assetWarnings = [];

    private readonly List<YearWarning> yearWarnings = [];

    private readonly List<(Guid UserId, string Text)> userWarnings = [];

    private readonly Dictionary<Guid, int> assetRows = [];

    private readonly HashSet<Guid> pricedAssets = [];

    /// <summary>
    /// The warnings every user sees, as a failed year of rates or a benchmark.
    /// </summary>
    public List<string> General { get; } = [];

    public int GeneralRows { get; set; }

    /// <summary>
    /// The requests of the source that succeeded, where a user's own assets do not count.
    /// </summary>
    public int GeneralSucceeded { get; set; }

    /// <summary>
    /// Whether a user's priced assets count as the succeeded requests once the user holds any of the source.
    /// </summary>
    public bool CountsAssets { get; init; }

    public string? Error { get; set; }

    /// <summary>
    /// The HTTP status of the request behind <see cref="Error"/>.
    /// </summary>
    public int? ErrorHttpStatus { get; set; }

    /// <summary>
    /// The HTTP status of a failed request behind a <see cref="General"/> warning.
    /// </summary>
    public int? GeneralHttpStatus { get; set; }

    public void Warn(Guid assetId, string text, int? httpStatus = null)
    {
        this.assetWarnings.Add(new AssetWarning(assetId, text, httpStatus));
    }

    /// <summary>
    /// A warning about one user's own records.
    /// </summary>
    public void WarnUser(Guid userId, string text)
    {
        this.userWarnings.Add((userId, text));
    }

    /// <summary>
    /// A warning about a year of rates, seen by the users whose transactions reach it.
    /// </summary>
    public void WarnYear(int year, string text, int? httpStatus)
    {
        this.yearWarnings.Add(new YearWarning(year, text, httpStatus));
    }

    public void AddRows(Guid assetId, int rows)
    {
        this.assetRows[assetId] = this.assetRows.GetValueOrDefault(assetId) + rows;
    }

    public void Priced(Guid assetId)
    {
        this.pricedAssets.Add(assetId);
    }

    /// <summary>
    /// The result a user sees.
    /// </summary>
    public PriceDownloadSourceItem For(DataSource source, PriceViewer viewer, IReadOnlyCollection<Guid> sourceAssets)
    {
        var warnings = this.Warnings(viewer);
        var newRows = this.GeneralRows + this.assetRows.Where(rows => viewer.ShowsAsset(rows.Key)).Sum(static rows => rows.Value);
        var succeeded = this.CountsAssets && sourceAssets.Any(viewer.ShowsAsset)
            ? this.pricedAssets.Count(viewer.ShowsAsset)
            : this.GeneralSucceeded;

        var outcome = (warnings.Count, this.Error) switch
        {
            (_, not null) => ImportOutcome.Failed,
            (0, _) => ImportOutcome.Succeeded,
            _ when succeeded == 0 => ImportOutcome.Failed,
            _ => ImportOutcome.SucceededWithWarnings,
        };

        return new PriceDownloadSourceItem
        {
            Source = source,
            Outcome = outcome,
            NewRows = newRows,
            Warnings = this.Error is null ? warnings : [.. warnings, this.Error],
        };
    }

    /// <summary>
    /// The HTTP status a failed run keeps for a user: that of what stopped it, else of the first failed request they see.
    /// </summary>
    public int? HttpStatus(PriceViewer viewer)
    {
        return this.ErrorHttpStatus
            ?? this.yearWarnings.Where(warning => viewer.ShowsYear(warning.Year)).Select(static warning => warning.HttpStatus)
                .Append(this.GeneralHttpStatus)
                .Concat(this.assetWarnings.Where(warning => viewer.ShowsAsset(warning.AssetId)).Select(static warning => warning.HttpStatus))
                .FirstOrDefault(static status => status is not null);
    }

    /// <summary>
    /// The warnings a user sees, without the error.
    /// </summary>
    public List<string> Warnings(PriceViewer viewer)
    {
        return this.yearWarnings
            .Where(warning => viewer.ShowsYear(warning.Year))
            .Select(static warning => warning.Text)
            .Concat(this.General)
            .Concat(this.assetWarnings.Where(warning => viewer.ShowsAsset(warning.AssetId)).Select(static warning => warning.Text))
            .Concat(this.userWarnings.Where(warning => viewer.ShowsUser(warning.UserId)).Select(static warning => warning.Text))
            .ToList();
    }

    private sealed record AssetWarning(Guid AssetId, string Text, int? HttpStatus);

    private sealed record YearWarning(int Year, string Text, int? HttpStatus);
}
