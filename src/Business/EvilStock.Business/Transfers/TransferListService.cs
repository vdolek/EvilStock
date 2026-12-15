using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Api.Contract.Transfers;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Domain.Trezor;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Transfers;

internal sealed class TransferListService(ApplicationDbContext dbContext, IDbContextFactory<ApplicationDbContext> contexts, TimeProvider clock) : ITransferListService
{
    public async Task<OpenTransferPageItem> ListUnpairedTransfers(int page, int pageSize, CancellationToken token)
    {
        var history = await this.Calculate(PragueCalendar.Today(clock), token);
        var unpaired = history.UnpairedTransfers.ToList();
        var open = unpaired.ToHashSet();

        // A transfer moves one asset.
        var transfers = await dbContext.Transactions
            .Where(transaction => unpaired.Contains(transaction.Id))
            .OrderByDescending(static transaction => transaction.Day)
            .ThenByDescending(static transaction => transaction.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(static transaction => new OpenTransfer(
                new OpenTransferItem
                {
                    TransactionId = transaction.Id,
                    Day = transaction.Day,
                    Portfolio = transaction.Portfolio!.Name,
                    Account = transaction.Portfolio.Account!.Name,
                    Platform = transaction.Portfolio.Account.Platform,
                    Kind = transaction.Kind,
                    Symbol = transaction.Entries.Min(static entry => entry.Asset!.Symbol) ?? "",
                    Quantity = transaction.Entries.Sum(static entry => Math.Abs(entry.Quantity)),
                    Counterparty = transaction.Note,
                    ExchangeCandidates = Array.Empty<ExchangeCandidateItem>(),
                },
                transaction.RawRecord!.ImportRun!.Source == DataSource.Trezor || transaction.RawRecord.ImportRun.Source == DataSource.Blockchain ? transaction.RawRecord.Content : null,
                transaction.Portfolio.AccountId,
                transaction.Entries.Count == 1 && transaction.Entries.All(static entry => entry.Asset!.Kind == AssetKind.Crypto)
                    ? transaction.Entries.Select(static entry => (Guid?)entry.AssetId).FirstOrDefault()
                    : null))
            .ToListAsync(token);

        // A candidate is reported itself, so dust is none.
        var candidates = (await this.ListExchangeCandidates(transfers, history.TransferValues, token))
            .FindAll(candidate => open.Contains(candidate.Item.TransactionId));

        return new OpenTransferPageItem
        {
            Items = transfers.ConvertAll(transfer => Settled(transfer, candidates, history.TransferValues)),
            Total = unpaired.Count,
        };
    }

    public async Task<ConfirmedTransferPageItem> ListConfirmedTransfers(int page, int pageSize, CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var history = await this.Calculate(today, token);

        // An exchange shows by its transfer out; its transfer in names the transfer out.
        var confirmed = dbContext.Transactions
            .Where(transaction => transaction.Confirmed && transaction.TransferOutTransactionId == null && transaction.Day <= today);

        var transfers = await confirmed
            .OrderByDescending(static transaction => transaction.Day)
            .ThenByDescending(static transaction => transaction.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(transaction => new ConfirmedTransfer(
                new ConfirmedTransferItem
                {
                    TransactionId = transaction.Id,
                    Day = transaction.Day,
                    Portfolio = transaction.Portfolio!.Name,
                    Account = transaction.Portfolio.Account!.Name,
                    Platform = transaction.Portfolio.Account.Platform,
                    Kind = transaction.Kind,
                    Symbol = transaction.Entries.Min(static entry => entry.Asset!.Symbol) ?? "",
                    Quantity = transaction.Entries.Sum(static entry => Math.Abs(entry.Quantity)),
                    ExchangedFor = dbContext.Transactions
                        .Where(other => other.TransferOutTransactionId == transaction.Id)
                        .SelectMany(static other => other.Entries)
                        .Min(static entry => entry.Asset!.Symbol),
                },
                transaction.RawRecord!.ImportRun!.Source == DataSource.Trezor || transaction.RawRecord.ImportRun.Source == DataSource.Blockchain ? transaction.RawRecord.Content : null))
            .ToListAsync(token);

        return new ConfirmedTransferPageItem
        {
            Items = transfers.ConvertAll(transfer => Detailed(transfer, history.TransferValues)),
            Total = await confirmed.CountAsync(token),
        };
    }

    public async Task<PairedTransferPageItem> ListPairedTransfers(int page, int pageSize, CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var history = await this.Calculate(today, token);

        var paired = dbContext.Transactions
            .Where(transaction => transaction.TransferOutTransactionId != null && !transaction.Confirmed && transaction.Day <= today);

        var transfers = await paired
            .OrderByDescending(static transaction => transaction.Day)
            .ThenByDescending(static transaction => transaction.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(static transaction => new PairedTransfer(
                new PairedTransferItem
                {
                    TransactionId = transaction.Id,
                    Day = transaction.Day,
                    From = new TransferSideItem
                    {
                        Portfolio = transaction.TransferOutTransaction!.Portfolio!.Name,
                        Account = transaction.TransferOutTransaction.Portfolio.Account!.Name,
                        Platform = transaction.TransferOutTransaction.Portfolio.Account.Platform,
                    },
                    To = new TransferSideItem
                    {
                        Portfolio = transaction.Portfolio!.Name,
                        Account = transaction.Portfolio.Account!.Name,
                        Platform = transaction.Portfolio.Account.Platform,
                    },
                    Symbol = transaction.Entries.Min(static entry => entry.Asset!.Symbol) ?? "",
                    Quantity = transaction.Entries.Sum(static entry => Math.Abs(entry.Quantity)),
                    Paid = transaction.TransferOutTransaction.RawRecord!.ImportRun!.Source == DataSource.AnyCoin
                        ? transaction.TransferOutTransaction.Entries.Sum(static entry => Math.Abs(entry.Quantity))
                        : null,
                },
                transaction.RawRecord!.ImportRun!.Source == DataSource.Trezor || transaction.RawRecord.ImportRun.Source == DataSource.Blockchain ? transaction.RawRecord.Content : null,
                transaction.TransferOutTransaction.RawRecord.ImportRun.Source == DataSource.Trezor || transaction.TransferOutTransaction.RawRecord.ImportRun.Source == DataSource.Blockchain
                    ? transaction.TransferOutTransaction.RawRecord.Content
                    : null))
            .ToListAsync(token);

        return new PairedTransferPageItem
        {
            Items = transfers.ConvertAll(transfer => Detailed(transfer, history.TransferValues)),
            Total = await paired.CountAsync(token),
        };
    }

    /// <summary>
    /// The history of every portfolio from its first day to today.
    /// </summary>
    private async Task<History> Calculate(DateOnly today, CancellationToken token)
    {
        var inputs = await HistoryInputs.Load(dbContext, contexts, today, token);
        var portfolioIds = await dbContext.Portfolios
            .Select(static portfolio => portfolio.Id)
            .ToHashSetAsync(token);

        return InvestmentHistory.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, portfolioIds, [], from: null, today).Selected;
    }

    /// <summary>
    /// The open coin transfers in of the accounts the coin transfers out leave.
    /// </summary>
    private async Task<List<ExchangeCandidate>> ListExchangeCandidates(List<OpenTransfer> transfers, IReadOnlyDictionary<Guid, decimal?> values, CancellationToken token)
    {
        var outs = transfers.Where(static transfer => transfer.Item.Kind == TransactionKind.TransferOut).ToList();

        if (outs.Count == 0)
            return [];

        var accountIds = outs.Select(static transfer => transfer.AccountId).ToHashSet();
        var firstDay = outs.Min(static transfer => transfer.Item.Day);
        var lastDay = outs.Max(static transfer => transfer.Item.Day).AddDays(1);

        var candidates = await dbContext.Transactions
            .Where(transaction => transaction.Kind == TransactionKind.TransferIn
                && transaction.TransferOutTransactionId == null
                && !transaction.Confirmed
                && accountIds.Contains(transaction.Portfolio!.AccountId)
                && transaction.Day >= firstDay
                && transaction.Day <= lastDay
                && transaction.Entries.Count == 1
                && transaction.Entries.All(static entry => entry.Asset!.Kind == AssetKind.Crypto))
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new ExchangeCandidate(
                new ExchangeCandidateItem
                {
                    TransactionId = transaction.Id,
                    Day = transaction.Day,
                    Portfolio = transaction.Portfolio!.Name,
                    Symbol = transaction.Entries.Single().Asset!.Symbol,
                    Quantity = Math.Abs(transaction.Entries.Single().Quantity),
                },
                transaction.Portfolio.AccountId,
                transaction.Entries.Single().AssetId))
            .ToListAsync(token);

        return candidates.ConvertAll(candidate => Valued(candidate, values));
    }

    private static OpenTransferItem Settled(OpenTransfer transfer, List<ExchangeCandidate> candidates, IReadOnlyDictionary<Guid, decimal?> values)
    {
        // The note is the type of the row, which names the counterparty.
        return transfer.Item with
        {
            Value = TransferValue(values, transfer.Item.TransactionId),
            ExplorerUrl = ExplorerUrl(transfer.Item.Symbol, transfer.TrezorContent),
            Counterparty = PortuCsv.CounterpartyOrDefault(transfer.Item.Counterparty ?? ""),
            ExchangeCandidates = ExchangeCandidates(transfer, candidates),
        };
    }

    private static ConfirmedTransferItem Detailed(ConfirmedTransfer transfer, IReadOnlyDictionary<Guid, decimal?> values)
    {
        return transfer.Item with
        {
            Value = transfer.Item.ExchangedFor is null ? TransferValue(values, transfer.Item.TransactionId) : null,
            ExplorerUrl = ExplorerUrl(transfer.Item.Symbol, transfer.TrezorContent),
        };
    }

    private static PairedTransferItem Detailed(PairedTransfer transfer, IReadOnlyDictionary<Guid, decimal?> values)
    {
        return transfer.Item with
        {
            Value = TransferValue(values, transfer.Item.TransactionId),
            ExplorerUrl = ExplorerUrl(transfer.Item.Symbol, transfer.InContent) ?? ExplorerUrl(transfer.Item.Symbol, transfer.OutContent),
        };
    }

    private static ExchangeCandidate Valued(ExchangeCandidate candidate, IReadOnlyDictionary<Guid, decimal?> values)
    {
        return candidate with { Item = candidate.Item with { Value = TransferValue(values, candidate.Item.TransactionId) } };
    }

    private static List<ExchangeCandidateItem> ExchangeCandidates(OpenTransfer transfer, List<ExchangeCandidate> candidates)
    {
        if (transfer.Item.Kind != TransactionKind.TransferOut || transfer.AssetId is not { } assetId)
            return [];

        var given = new CryptoTransfer(transfer.Item.TransactionId, TransactionKind.TransferOut, transfer.Item.Day, transfer.AccountId, assetId, Quantity: 0, TransactionId: null);

        return
        [
            .. candidates
                .Where(candidate => CryptoExchanges.Fits(given, new CryptoTransfer(candidate.Item.TransactionId, TransactionKind.TransferIn, candidate.Item.Day, candidate.AccountId, candidate.AssetId, Quantity: 0, TransactionId: null)))
                .Select(static candidate => candidate.Item),
        ];
    }

    private static decimal? TransferValue(IReadOnlyDictionary<Guid, decimal?> values, Guid transactionId)
    {
        return values.GetValueOrDefault(transactionId) is { } value ? Math.Round(Math.Abs(value), 2, MidpointRounding.AwayFromZero) : null;
    }

    private static string? ExplorerUrl(string symbol, string? trezorContent)
    {
        return CryptoTransferPairing.TransactionId(trezorContent) is { } transactionId
            ? BlockExplorer.TransactionUrl(symbol, transactionId)?.AbsoluteUri
            : null;
    }

    /// <summary>
    /// <c>TrezorContent</c> is the row of a Trezor export or the record of a chain transaction; <c>AssetId</c> is the coin of a coin transfer.
    /// </summary>
    private sealed record OpenTransfer(OpenTransferItem Item, string? TrezorContent, Guid AccountId, Guid? AssetId);

    private sealed record ConfirmedTransfer(ConfirmedTransferItem Item, string? TrezorContent);

    private sealed record PairedTransfer(PairedTransferItem Item, string? InContent, string? OutContent);

    private sealed record ExchangeCandidate(ExchangeCandidateItem Item, Guid AccountId, Guid AssetId);
}
