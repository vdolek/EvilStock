using System.Diagnostics;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Revolut;

/// <summary>
/// The transactions of a Revolut crypto account, a portfolio for each coin, which holds no cash: a buy is a deposit and
/// a buy, a sale a sale and a withdrawal. A sale and a buy in the same second are an exchange: the sale's proceeds move
/// to the portfolio of the bought coin and pay for it.
/// </summary>
public static class RevolutBooking
{
    private const int Places = 18;

    // Revolut renamed the coin; the statement keeps the old symbol.
    private static readonly Dictionary<string, string> Renamed = new(StringComparer.Ordinal) { ["TON"] = "GRAM" };

    /// <summary>
    /// The symbol of the asset a coin of the statement is kept as.
    /// </summary>
    public static string AssetSymbol(string coin)
    {
        return Renamed.GetValueOrDefault(coin, coin);
    }

    /// <summary>
    /// The row key a dedupe key or a source key belongs to.
    /// </summary>
    public static string RowKey(string key)
    {
        var separator = key.IndexOf('/', StringComparison.Ordinal);

        return separator < 0 ? key : key[..separator];
    }

    /// <summary>
    /// The transactions of the rows. A buy credits the quantity less the fee's share, since Revolut takes the fee in
    /// coins; a send takes its fee in coins on top. A stake and an unstake change nothing.
    /// </summary>
    public static RevolutBookingResult Book(IReadOnlyList<RevolutRow> rows)
    {
        var exchanges = Exchanges(rows);
        var exchangeBuys = exchanges.Values.ToHashSet();
        var transactions = new List<RevolutTransaction>();
        var unbooked = new List<RevolutRow>();

        foreach (var row in rows.OrderBy(static row => row.Time).ThenBy(static row => row.Line))
        {
            if (row.Type is RevolutRowType.Stake or RevolutRowType.Unstake)
                unbooked.Add(row);
            else if (exchanges.TryGetValue(row, out var buy))
                transactions.AddRange(Exchange(row, buy));
            else if (!exchangeBuys.Contains(row))
                transactions.AddRange(Book(row));
        }

        return new RevolutBookingResult(transactions, unbooked);
    }

    private static List<RevolutTransaction> Book(RevolutRow row)
    {
        return row.Type switch
        {
            RevolutRowType.Buy => Purchase(row, row.Value!),
            RevolutRowType.Sell => Sale(row, row.Value!.Currency, row.Value.Amount - row.Fees!.Amount),
            RevolutRowType.Send => Sending(row),
            RevolutRowType.StakingReward => [Transaction(row, TransactionKind.StakingReward, "reward", Coin(row, row.Quantity))],
            RevolutRowType.LearnReward => [Transaction(row, TransactionKind.Reward, "reward", Coin(row, row.Quantity))],
            RevolutRowType.Stake or RevolutRowType.Unstake => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }

    private static List<RevolutTransaction> Purchase(RevolutRow row, RevolutMoney value)
    {
        return
        [
            Transaction(row, TransactionKind.Deposit, "deposit", Cash(value.Currency, value.Amount)),
            Transaction(row, TransactionKind.Buy, "buy", Cash(value.Currency, -value.Amount), Coin(row, Credited(row))) with { Fee = Fee(row) },
        ];
    }

    private static List<RevolutTransaction> Sale(RevolutRow row, string currency, decimal proceeds)
    {
        return
        [
            Transaction(row, TransactionKind.Sell, "sell", Coin(row, -row.Quantity), Cash(currency, proceeds)) with { Fee = Fee(row) },
            Transaction(row, TransactionKind.Withdrawal, "withdrawal", Cash(currency, -proceeds)),
        ];
    }

    /// <summary>
    /// The sale and the transfer of its proceeds in the sold coin's portfolio; the transfer and the buy for the same
    /// proceeds in the bought coin's, as the two rows value the coins at different prices.
    /// </summary>
    private static List<RevolutTransaction> Exchange(RevolutRow sell, RevolutRow buy)
    {
        var currency = sell.Value!.Currency;
        var proceeds = sell.Value.Amount - sell.Fees!.Amount;
        var transferOut = Transaction(sell, TransactionKind.TransferOut, "transfer", Cash(currency, -proceeds));

        return
        [
            Transaction(sell, TransactionKind.Sell, "sell", Coin(sell, -sell.Quantity), Cash(currency, proceeds)) with { Fee = Fee(sell) },
            transferOut,
            Transaction(buy, TransactionKind.TransferIn, "transfer", Cash(currency, proceeds)) with { TransferOutKey = transferOut.DedupeKey },
            Transaction(buy, TransactionKind.Buy, "buy", Cash(currency, -proceeds), Coin(buy, Credited(buy))) with { Fee = Fee(buy) },
        ];
    }

    private static List<RevolutTransaction> Sending(RevolutRow row)
    {
        var send = Transaction(row, TransactionKind.TransferOut, "send", Coin(row, -row.Quantity));

        if (row.Fees is not { Amount: > 0 } fees)
            return [send];

        return [send, Transaction(row, TransactionKind.Fee, "fee", Coin(row, -Round(row.Quantity * (fees.Amount / row.Value!.Amount))))];
    }

    /// <summary>
    /// Each sale with the buy of another asset in the same second and currency, in order.
    /// </summary>
    private static Dictionary<RevolutRow, RevolutRow> Exchanges(IReadOnlyList<RevolutRow> rows)
    {
        var buys = rows
            .Where(static row => row.Type == RevolutRowType.Buy)
            .OrderBy(static row => row.Line)
            .GroupBy(static row => row.Time)
            .ToDictionary(static group => group.Key, static group => group.ToList());
        var exchanges = new Dictionary<RevolutRow, RevolutRow>();

        foreach (var sell in rows.Where(static row => row.Type == RevolutRowType.Sell).OrderBy(static row => row.Line))
        {
            var buy = buys.GetValueOrDefault(sell.Time)?.Find(buy => !string.Equals(AssetSymbol(buy.Coin), AssetSymbol(sell.Coin), StringComparison.Ordinal)
                && string.Equals(buy.Value!.Currency, sell.Value!.Currency, StringComparison.Ordinal));

            if (buy is null)
                continue;

            buys[sell.Time].Remove(buy);
            exchanges[sell] = buy;
        }

        return exchanges;
    }

    private static decimal Credited(RevolutRow buy)
    {
        return Round(buy.Quantity * ((buy.Value!.Amount - buy.Fees!.Amount) / buy.Value.Amount));
    }

    private static decimal? Fee(RevolutRow row)
    {
        return row.Fees is { Amount: > 0 } fees ? fees.Amount : null;
    }

    private static decimal Round(decimal quantity)
    {
        return Math.Round(quantity, Places, MidpointRounding.AwayFromZero);
    }

    private static RevolutEntry Coin(RevolutRow row, decimal quantity)
    {
        return new RevolutEntry(AssetSymbol(row.Coin), Currency: false, quantity);
    }

    private static RevolutEntry Cash(string currency, decimal quantity)
    {
        return new RevolutEntry(currency, Currency: true, quantity);
    }

    private static RevolutTransaction Transaction(RevolutRow row, TransactionKind kind, string part, params RevolutEntry[] entries)
    {
        return new RevolutTransaction(row, AssetSymbol(row.Coin), kind, $"{row.Key}/{part}", entries);
    }
}
