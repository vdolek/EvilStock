using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.AnyCoin;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.AnyCoin;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.AnyCoin;

internal sealed class AnyCoinImportService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    AnyCoinPurchasePairing pairing,
    ImportRunRecorder runs,
    TimeProvider clock,
    ILogger<AnyCoinImportService> logger) : IAnyCoinImportService
{
    public async Task<AnyCoinImportResult> ImportAnyCoin(Guid accountId, Stream content, CancellationToken token)
    {
        var platform = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .Select(static account => (Platform?)account.Platform)
            .SingleOrDefaultAsync(token);

        if (platform is null)
            return AnyCoinImportFailure.AccountNotFound;

        if (platform != Platform.Trezor)
            return AnyCoinImportFailure.NotTrezorAccount;

        using var reader = new StreamReader(content, Encoding.UTF8);

        var text = await reader.ReadToEndAsync(token);
        var started = clock.GetUtcNow().UtcDateTime;

        try
        {
            var rows = AnyCoinExport.Parse(text, InvestmentSelection.FirstDay, PragueCalendar.Today(clock));

            await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

            // The purchases pair with the arrivals a Trezor upload brings.
            await locks.AcquireForTransaction(LockName.CryptoImport, token);

            // A delete of the account may have finished while the upload waited.
            if (!await dbContext.Accounts.AnyAsync(account => account.Id == accountId, token))
                return AnyCoinImportFailure.AccountNotFound;

            var item = await this.Import(accountId, rows, started, token);

            await transaction.CommitAsync(token);

            logger.LogInformation(
                "AnyCoin import {ImportRunId} into account {AccountId}: {NewPurchases} new, {KnownPurchases} known, {PairedPurchases} paired, {WaitingPurchases} waiting",
                item.ImportRunId,
                accountId,
                item.NewPurchases,
                item.KnownPurchases,
                item.PairedPurchases,
                item.WaitingPurchases.Count);

            return item;
        }
        catch (AnyCoinFormatException exception)
        {
            return await this.Reject(accountId, started, exception, token);
        }
    }

    private async Task<AnyCoinImportItem> Import(Guid accountId, IReadOnlyList<AnyCoinRow> rows, DateTime started, CancellationToken token)
    {
        var run = runs.Start(DataSource.AnyCoin, accountId, started);

        // A purchase goes to one wallet, whichever account brought it.
        var known = await dbContext.RawRecords
            .Where(static record => record.ImportRun!.Source == DataSource.AnyCoin
                && record.ImportRun.Deleted == null
                && record.SourceKey != null)
            .Select(static record => record.SourceKey!)
            .ToHashSetAsync(StringComparer.Ordinal, token);

        var added = rows
            .Where(row => !known.Contains(row.Uid))
            .ToList();

        this.AddRows(added, run);
        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        var paired = await pairing.Pair(accountId, token);
        var waiting = await pairing.ListWaiting(accountId, token);
        var warnings = AnyCoinWarnings.Ambiguous(paired.Ambiguous);
        var outcome = await runs.Finish(run, added.Count, warnings, token);

        return new AnyCoinImportItem
        {
            ImportRunId = run.Id,
            Outcome = outcome,
            NewPurchases = added.Count,
            KnownPurchases = rows.Count - added.Count,
            PairedPurchases = paired.Pairs.Count,
            WaitingPurchases = WaitingItems(waiting.GetValueOrDefault(accountId, [])),
            Warnings = warnings,
        };
    }

    /// <summary>
    /// Stores each purchase as its row came, known by its identifier.
    /// </summary>
    private void AddRows(IReadOnlyList<AnyCoinRow> rows, ImportRun run)
    {
        foreach (var row in rows)
        {
            var columns = AnyCoinExport.Columns
                .Zip(row.Columns)
                .ToDictionary(static pair => pair.First, static pair => pair.Second, StringComparer.Ordinal);

            dbContext.RawRecords.Add(new RawRecord { ImportRun = run, Line = row.Line, Content = JsonSerializer.Serialize(columns), SourceKey = row.Uid });
        }
    }

    private static List<AnyCoinPurchaseItem> WaitingItems(Dictionary<Guid, WaitingPurchase> waiting)
    {
        return waiting.Values
            .OrderBy(static purchase => purchase.Row.Day)
            .ThenBy(static purchase => purchase.Row.Coin, StringComparer.Ordinal)
            .Select(static purchase => new AnyCoinPurchaseItem { Day = purchase.Row.Day, Symbol = purchase.Row.Coin })
            .ToList();
    }

    /// <summary>
    /// Records the refused file; the reason names the line and the rule, never the content.
    /// </summary>
    private async Task<AnyCoinImportRejection> Reject(Guid accountId, DateTime started, AnyCoinFormatException exception, CancellationToken token)
    {
        await runs.Fail(DataSource.AnyCoin, accountId, started, string.Create(CultureInfo.InvariantCulture, $"Řádek {exception.Line}: {exception.Reason}"), token);

        logger.LogWarning("AnyCoin import into account {AccountId} refused at line {Line}", accountId, exception.Line);

        return new AnyCoinImportRejection(exception.Line, exception.Reason);
    }
}
