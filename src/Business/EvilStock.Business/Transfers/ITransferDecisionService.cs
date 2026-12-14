namespace EvilBrains.EvilStock.Business.Transfers;

/// <summary>
/// What the user decides about a transfer without its other side.
/// </summary>
public interface ITransferDecisionService
{
    /// <summary>
    /// Takes the transfer for a deposit or a withdrawal; it counts as before and is no longer reported.
    /// </summary>
    public Task<TransferDecisionOutcome> ConfirmTransfer(Guid transactionId, CancellationToken token);

    /// <summary>
    /// Pairs a coin transfer out with a transfer in of another coin as an exchange.
    /// </summary>
    public Task<TransferDecisionOutcome> ExchangeTransfer(Guid transferOutId, Guid transferInId, CancellationToken token);

    /// <summary>
    /// Takes back a confirmation, or an exchange by either of its sides; the transfers are unpaired again and pair
    /// where they can.
    /// </summary>
    public Task<TransferDecisionOutcome> TakeBackTransfer(Guid transactionId, CancellationToken token);
}
