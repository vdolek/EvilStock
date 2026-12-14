using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Transfers;

internal sealed class TransferDecisionService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    PortuTransferPairing pairing,
    CryptoTransferPairing cryptoPairing,
    AnyCoinPurchasePairing purchasePairing,
    ILogger<TransferDecisionService> logger) : ITransferDecisionService
{
    public async Task<TransferDecisionOutcome> ConfirmTransfer(Guid transactionId, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);
        await this.Lock(token);

        var confirmed = await this.Open()
            .Where(open => open.Id == transactionId)
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static open => open.Confirmed, valueExpression: true), token);

        if (confirmed == 0)
            return await this.Missing(transactionId, TransferDecisionOutcome.NotOpen, token);

        await transaction.CommitAsync(token);
        logger.LogInformation("Transfer {TransactionId} was confirmed", transactionId);

        return TransferDecisionOutcome.Done;
    }

    public async Task<TransferDecisionOutcome> ExchangeTransfer(Guid transferOutId, Guid transferInId, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);
        await this.Lock(token);

        // An exchange gives one coin and receives another.
        var transfers = await this.Open()
            .Where(open => open.Id == transferOutId || open.Id == transferInId)
            .Where(static open => open.Entries.Count == 1 && open.Entries.All(static entry => entry.Asset!.Kind == AssetKind.Crypto))
            .Select(static open => new CryptoTransfer(open.Id, open.Kind, open.Day, open.Portfolio!.AccountId, open.Entries.Single().AssetId, Quantity: 0, TransactionId: null))
            .ToListAsync(token);

        var given = transfers.Find(transfer => transfer.Id == transferOutId);
        var received = transfers.Find(transfer => transfer.Id == transferInId);

        if (given is null || received is null)
            return await this.Refused(given is null ? transferOutId : transferInId, token);

        if (!CryptoExchanges.Fits(given, received))
            return TransferDecisionOutcome.NotExchangeable;

        await dbContext.Transactions
            .Where(open => open.Id == transferInId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static open => open.TransferOutTransactionId, transferOutId)
                    .SetProperty(static open => open.Confirmed, valueExpression: true),
                token);

        await dbContext.Transactions
            .Where(open => open.Id == transferOutId)
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static open => open.Confirmed, valueExpression: true), token);

        await transaction.CommitAsync(token);
        logger.LogInformation("Transfer {TransferOutId} was paired with {TransferInId} as an exchange", transferOutId, transferInId);

        return TransferDecisionOutcome.Done;
    }

    public async Task<TransferDecisionOutcome> TakeBackTransfer(Guid transactionId, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);
        await this.Lock(token);

        var decided = await dbContext.Transactions
            .Where(confirmed => confirmed.Id == transactionId && confirmed.Confirmed)
            .Select(confirmed => new Decided(
                confirmed.Kind == TransactionKind.TransferIn ? confirmed.TransferOutTransactionId : confirmed.Id,
                confirmed.Kind == TransactionKind.TransferIn
                    ? confirmed.Id
                    : dbContext.Transactions.Where(other => other.TransferOutTransactionId == confirmed.Id).Select(static other => (Guid?)other.Id).FirstOrDefault()))
            .SingleOrDefaultAsync(token);

        if (decided is null)
            return await this.Missing(transactionId, TransferDecisionOutcome.NotConfirmed, token);

        await dbContext.Transactions
            .Where(side => side.Id == decided.TransferInId)
            .ExecuteUpdateAsync(
                static setters => setters
                    .SetProperty(static side => side.TransferOutTransactionId, (Guid?)null)
                    .SetProperty(static side => side.Confirmed, valueExpression: false),
                token);

        await dbContext.Transactions
            .Where(side => side.Id == transactionId || side.Id == decided.TransferOutId)
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static side => side.Confirmed, valueExpression: false), token);

        await pairing.Pair(token);
        await cryptoPairing.Pair(token);
        await purchasePairing.Pair(accountId: null, token);
        await transaction.CommitAsync(token);
        logger.LogInformation("The decision on transfer {TransactionId} was taken back", transactionId);

        return TransferDecisionOutcome.Done;
    }

    /// <summary>
    /// Transfers the pairings of every source may change. The locks are always taken in this order.
    /// </summary>
    private async Task Lock(CancellationToken token)
    {
        await locks.AcquireForTransaction(LockName.PortuImport, token);
        await locks.AcquireForTransaction(LockName.CryptoImport, token);
    }

    /// <summary>
    /// The transfers without their other side that the user did not decide on.
    /// </summary>
    private IQueryable<Transaction> Open()
    {
        return dbContext.Transactions
            .Where(transaction => !transaction.Confirmed
                && ((transaction.Kind == TransactionKind.TransferIn && transaction.TransferOutTransactionId == null)
                    || (transaction.Kind == TransactionKind.TransferOut && !dbContext.Transactions.Any(other => other.TransferOutTransactionId == transaction.Id))));
    }

    /// <summary>
    /// Why a side of an exchange was not among the open coin transfers.
    /// </summary>
    private async Task<TransferDecisionOutcome> Refused(Guid transactionId, CancellationToken token)
    {
        if (await this.Open().AnyAsync(open => open.Id == transactionId, token))
            return TransferDecisionOutcome.NotExchangeable;

        return await this.Missing(transactionId, TransferDecisionOutcome.NotOpen, token);
    }

    private async Task<TransferDecisionOutcome> Missing(Guid transactionId, TransferDecisionOutcome otherwise, CancellationToken token)
    {
        return await dbContext.Transactions.AnyAsync(transaction => transaction.Id == transactionId, token)
            ? otherwise
            : TransferDecisionOutcome.NotFound;
    }

    /// <summary>
    /// The sides of a decision; a confirmed transfer has one.
    /// </summary>
    private sealed record Decided(Guid? TransferOutId, Guid? TransferInId);
}
