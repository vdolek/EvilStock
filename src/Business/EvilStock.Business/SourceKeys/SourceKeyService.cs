using System.Diagnostics;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Api.Contract.SourceKeys;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Business.Wallets.BnbSmartChain;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.SourceKeys;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.SourceKeys;

internal sealed class SourceKeyService(
    ApplicationDbContext dbContext,
    ISourceKeyCipher cipher,
    ISourceKeyStore keys,
    ITrading212Client trading212,
    INodeRealClient nodeReal,
    Trading212DownloadSignal trading212Downloads,
    TimeProvider clock,
    ILogger<SourceKeyService> logger) : ISourceKeyService
{
    private static readonly KeySource[] Sources = [KeySource.Trading212, KeySource.NodeReal];

    public async Task<SourceKeyListItem> ListSourceKeys(CancellationToken token)
    {
        var saved = await dbContext.SourceKeys
            .Select(static key => new SavedKey(key.Source, key.Secret, key.Hint, key.Saved))
            .ToListAsync(token);

        var items = new List<SourceKeyItem>();

        foreach (var source in Sources)
        {
            var key = saved.SingleOrDefault(key => key.Source == source);

            items.Add(new SourceKeyItem
            {
                Source = source,
                Saved = key?.Saved,
                Hint = key?.Hint,
                Unreadable = key is not null && cipher.Decrypt(source, key.Secret) is null,
                LastRun = key is null ? null : await this.FindLastRun(source, key.Saved, token),
            });
        }

        return new SourceKeyListItem { EncryptionConfigured = cipher.Configured, Items = items };
    }

    public async Task<SourceKeySaveOutcome> SaveTrading212Key(Trading212KeySave request, CancellationToken token)
    {
        var secret = new SourceSecret { ApiKey = request.ApiKey.Trim(), ApiSecret = request.ApiSecret.Trim() };

        if (!SourceKeyFormat.IsTrading212Part(secret.ApiKey) || !SourceKeyFormat.IsTrading212Part(secret.ApiSecret))
            return SourceKeySaveOutcome.Invalid;

        var outcome = await this.Save(KeySource.Trading212, secret, token);

        if (outcome == SourceKeySaveOutcome.Saved)
            trading212Downloads.Request();

        return outcome;
    }

    public async Task<SourceKeySaveOutcome> SaveNodeRealKey(NodeRealKeySave request, CancellationToken token)
    {
        var secret = new SourceSecret { ApiKey = request.ApiKey.Trim() };

        if (!SourceKeyFormat.IsNodeRealKey(secret.ApiKey))
            return SourceKeySaveOutcome.Invalid;

        return await this.Save(KeySource.NodeReal, secret, token);
    }

    public async Task<SourceKeyCheckOutcome> CheckSourceKey(KeySource source, CancellationToken token)
    {
        if (await keys.FindSourceSecret(source, token) is not { } secret)
            return SourceKeyCheckOutcome.NotSet;

        return await this.Ask(source, secret, token) switch
        {
            true => SourceKeyCheckOutcome.Accepted,
            false => SourceKeyCheckOutcome.Rejected,
            null => SourceKeyCheckOutcome.Unreachable,
        };
    }

    public async Task<SourceKeyDeleteOutcome> DeleteSourceKey(KeySource source, CancellationToken token)
    {
        var deleted = await dbContext.SourceKeys
            .Where(key => key.Source == source)
            .ExecuteDeleteAsync(token);

        if (deleted == 0)
            return SourceKeyDeleteOutcome.NotSet;

        logger.LogInformation("The key of {Source} was deleted", source);

        return SourceKeyDeleteOutcome.Deleted;
    }

    private async Task<SourceKeySaveOutcome> Save(KeySource source, SourceSecret secret, CancellationToken token)
    {
        if (!cipher.Configured)
            return SourceKeySaveOutcome.NoEncryptionKey;

        var accepted = await this.Ask(source, secret, token);

        if (accepted is not true)
            return accepted is null ? SourceKeySaveOutcome.Unreachable : SourceKeySaveOutcome.Rejected;

        var encrypted = cipher.Encrypt(source, secret);
        var hint = SourceKeyFormat.Hint(secret.ApiKey);
        var saved = clock.GetUtcNow().UtcDateTime;

        // One statement, so two saves at once leave the later key instead of a failure.
        await dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "SourceKeys" ("Source", "Secret", "Hint", "Saved") VALUES ({(int)source}, {encrypted}, {hint}, {saved})
            ON CONFLICT ("Source") DO UPDATE SET "Secret" = excluded."Secret", "Hint" = excluded."Hint", "Saved" = excluded."Saved"
            """,
            token);

        logger.LogInformation("The key of {Source} was saved", source);

        return SourceKeySaveOutcome.Saved;
    }

    /// <summary>
    /// Whether the source accepts the key, or none when it cannot tell.
    /// </summary>
    private async Task<bool?> Ask(KeySource source, SourceSecret secret, CancellationToken token)
    {
        try
        {
            return source switch
            {
                KeySource.Trading212 => await trading212.CheckKey(secret, token),
                KeySource.NodeReal => await nodeReal.CheckKey(secret.ApiKey, token),
                _ => throw new UnreachableException(),
            };
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException || (exception is TaskCanceledException && !token.IsCancellationRequested))
        {
            logger.LogWarning("The key of {Source} could not be checked: {ExceptionType}", source, exception.GetType().Name);

            return null;
        }
    }

    /// <summary>
    /// The last run of the source since the key was saved.
    /// </summary>
    private async Task<ImportRunItem?> FindLastRun(KeySource source, DateTime saved, CancellationToken token)
    {
        var dataSource = source switch
        {
            KeySource.Trading212 => DataSource.Trading212,
            KeySource.NodeReal => DataSource.Blockchain,
            _ => throw new UnreachableException(),
        };

        return await dbContext.ImportRuns
            .Where(run => run.Source == dataSource && run.Started >= saved)
            .OrderByDescending(static run => run.Started)
            .ThenByDescending(static run => run.Id)
            .Select(ImportRunItems.FromRun)
            .FirstOrDefaultAsync(token);
    }

    private sealed record SavedKey(KeySource Source, byte[] Secret, string Hint, DateTime Saved);
}
