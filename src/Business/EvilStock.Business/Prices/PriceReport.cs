using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// What one source of a price download brought, kept by asset so that a user sees only the assets they hold.
/// </summary>
internal sealed class PriceReport
{
    private readonly List<AssetWarning> assetWarnings = [];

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

    public void Warn(Guid assetId, string text)
    {
        this.assetWarnings.Add(new AssetWarning(assetId, text));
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
    /// The result a user sees: the general part and the assets the user holds or no user holds.
    /// </summary>
    public PriceDownloadSourceItem For(DataSource source, Func<Guid, bool> shown, IReadOnlyCollection<Guid> sourceAssets)
    {
        var warnings = this.Warnings(shown);
        var newRows = this.GeneralRows + this.assetRows.Where(rows => shown(rows.Key)).Sum(static rows => rows.Value);
        var succeeded = this.CountsAssets && sourceAssets.Any(shown)
            ? this.pricedAssets.Count(shown)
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
    /// The warnings a user sees, without the error.
    /// </summary>
    public List<string> Warnings(Func<Guid, bool> shown)
    {
        return this.General
            .Concat(this.assetWarnings.Where(warning => shown(warning.AssetId)).Select(static warning => warning.Text))
            .ToList();
    }

    private sealed record AssetWarning(Guid AssetId, string Text);
}
