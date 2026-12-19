using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Portu;

/// <summary>
/// The transaction export of a Portu account: semicolon separated, Czech numbers, newest day first.
/// </summary>
public static class PortuCsv
{
    public const string Header = "Datum;Název;Typ;Symbol;ISIN;Kusy / Pozice;Popis;Cena;Hodnota;Měna;Srážková daň;Hrubá výše dividendy";

    /// <summary>
    /// Real exports hold thousands of rows.
    /// </summary>
    public const int MaxRows = 20_000;

    public const int TypeMaxLength = 200;

    private const int SymbolMaxLength = 32;

    // Far below the 20 integer digits of the database's numbers, so a value over a quantity stays a decimal.
    private const decimal MaxNumber = 1e12m;

    private const int MaxPlaces = 8;

    private const string TypeSeparator = " – ";

    private const string TransferOutPrefix = "Převod do ";

    private const string TransferInPrefix = "Převod z ";

    private static readonly string[] HeaderColumns = Header.Split(';');

    private static readonly Dictionary<string, TransactionKind> Kinds = new(StringComparer.Ordinal)
    {
        ["Vklad z bankovního účtu"] = TransactionKind.Deposit,
        ["Výběr na bankovní účet"] = TransactionKind.Withdrawal,
        ["Nákup"] = TransactionKind.Buy,
        ["Prodej"] = TransactionKind.Sell,
        ["Forex nákup"] = TransactionKind.CurrencyExchange,
        ["Forex prodej"] = TransactionKind.CurrencyExchange,
        ["Dividenda"] = TransactionKind.Dividend,
        ["Navrácení kapitálu"] = TransactionKind.CapitalReturn,
        ["Poplatek"] = TransactionKind.Fee,
        ["Sleva na poplatku"] = TransactionKind.Fee,
        ["Poplatek za předčasný výběr"] = TransactionKind.Fee,
    };

    private static readonly NumberFormatInfo CzechNumbers = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = " ", NegativeSign = "-" };

    /// <summary>
    /// The names of the columns of a row, in order.
    /// </summary>
    public static IReadOnlyList<string> Columns => HeaderColumns;

    /// <summary>
    /// Every row, or a <see cref="PortuFormatException"/> naming the first row the import does not understand; a day
    /// outside <paramref name="firstDay"/> to <paramref name="lastDay"/> is one.
    /// </summary>
    public static IReadOnlyList<PortuRow> Parse(string text, DateOnly firstDay, DateOnly lastDay)
    {
        var lines = text
            .TrimStart('﻿')
            .Split('\n')
            .Select(static line => line.TrimEnd('\r'))
            .ToList();

        if (!string.Equals(lines[0], Header, StringComparison.Ordinal))
            throw new PortuFormatException(1, "Hlavička neodpovídá exportu transakcí Portu.");

        if (lines.Count > MaxRows + 2)
            throw new PortuFormatException(MaxRows + 2, string.Create(CultureInfo.InvariantCulture, $"Soubor má víc než {MaxRows} řádků."));

        var rows = new List<PortuRow>();
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var index = 1; index < lines.Count; index++)
        {
            if (lines[index].Length == 0)
                continue;

            if (lines[index].Any(char.IsControl))
                throw new PortuFormatException(index + 1, "Řádek obsahuje řídicí znak.");

            // Identical rows of one day are told apart by their order.
            var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(lines[index])));
            var ordinal = seen.GetValueOrDefault(hash);

            seen[hash] = ordinal + 1;
            var row = Row(index + 1, lines[index], string.Create(CultureInfo.InvariantCulture, $"{hash}-{ordinal}"));

            if (row.Day < firstDay || row.Day > lastDay)
                throw new PortuFormatException(row.Line, "Datum je před rokem 2000 nebo v budoucnosti.");

            rows.Add(row);
        }

        return rows;
    }

    /// <summary>
    /// The other portfolio a transfer names in its type, trimmed; <see langword="null"/> for any other type or a blank
    /// name.
    /// </summary>
    public static string? CounterpartyOrDefault(string type)
    {
        var head = type.Split(TypeSeparator)[0];

        if (head.StartsWith(TransferOutPrefix, StringComparison.Ordinal))
            return InvestmentName.ParseOrDefault(head[TransferOutPrefix.Length..]);

        if (head.StartsWith(TransferInPrefix, StringComparison.Ordinal))
            return InvestmentName.ParseOrDefault(head[TransferInPrefix.Length..]);

        return null;
    }

    private static PortuRow Row(int line, string text, string dedupeKey)
    {
        var columns = text.Split(';');

        if (columns.Length != HeaderColumns.Length)
            throw new PortuFormatException(line, "Řádek nemá 12 sloupců.");

        if (!DateOnly.TryParseExact(columns[0], "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            throw new PortuFormatException(line, "Datum není ve tvaru dd.MM.yyyy.");

        var portfolio = InvestmentName.ParseOrDefault(columns[1])
            ?? throw new PortuFormatException(line, "Název portfolia chybí nebo je delší než 100 znaků.");

        // The type separates its parts by the dash, so a transfer could not name such a portfolio.
        if (portfolio.Contains(TypeSeparator, StringComparison.Ordinal))
            throw new PortuFormatException(line, "Název portfolia obsahuje pomlčku s mezerami.");

        if (columns[2].Length > TypeMaxLength)
            throw new PortuFormatException(line, "Typ je delší než 200 znaků.");

        var (kind, counterparty) = Kind(line, columns[2]);
        var symbol = Optional(columns[3]);
        var isin = Optional(columns[4]);
        var quantity = Number(line, columns[5], "Kusy / Pozice");
        var price = Number(line, columns[7], "Cena");
        var value = Number(line, columns[8], "Hodnota") ?? throw new PortuFormatException(line, "Chybí hodnota.");
        var currency = columns[9];
        var gross = Number(line, columns[11], "Hrubá výše dividendy");

        if (currency is not { Length: 3 } || !currency.All(char.IsAsciiLetterUpper))
            throw new PortuFormatException(line, "Měna není třípísmenný kód.");

        var row = new PortuRow(line, day, portfolio, kind, columns[2], counterparty, symbol, isin, quantity, price, value, currency, gross, columns, dedupeKey);

        Validate(row);

        return row;
    }

    private static RowKind Kind(int line, string type)
    {
        var head = type.Split(TypeSeparator)[0];

        if (Kinds.TryGetValue(head, out var kind))
            return new RowKind(kind, Counterparty: null);

        var counterparty = CounterpartyOrDefault(type)
            ?? throw new PortuFormatException(line, "Neznámý typ transakce.");

        return new RowKind(head.StartsWith(TransferOutPrefix, StringComparison.Ordinal) ? TransactionKind.TransferOut : TransactionKind.TransferIn, counterparty);
    }

    /// <summary>
    /// A fund changes hands with its symbol, ISIN, units and price; cash alone has none of them.
    /// </summary>
    private static void Validate(PortuRow row)
    {
        var fund = row.Kind is TransactionKind.Buy or TransactionKind.Sell
            || (row.Kind is TransactionKind.TransferOut or TransactionKind.TransferIn && row.Symbol is not null);

        if (fund && (row.Symbol is not { Length: <= SymbolMaxLength } || row.Isin is not { Length: 12 } || row.Quantity is not > 0 || row.Price is not > 0))
            throw new PortuFormatException(row.Line, "Obchod s fondem nemá symbol, ISIN, kladné kusy nebo cenu.");

        if (!fund && row.Quantity is not null)
            throw new PortuFormatException(row.Line, "Pohyb hotovosti má vyplněné kusy.");

        var signed = row.Kind switch
        {
            TransactionKind.Deposit => row.Value > 0,
            TransactionKind.Withdrawal => row.Value < 0,
            TransactionKind.TransferOut => row.Value <= 0,
            TransactionKind.TransferIn => row.Value >= 0,
            TransactionKind.Buy or TransactionKind.Sell or TransactionKind.CurrencyExchange or TransactionKind.Dividend
                or TransactionKind.CapitalReturn or TransactionKind.Fee => true,
            TransactionKind.Interest or TransactionKind.StockSplit or TransactionKind.Reward or TransactionKind.Exchange
                or TransactionKind.Vesting or TransactionKind.StakingReward => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };

        if (!signed)
            throw new PortuFormatException(row.Line, "Hodnota má opačné znaménko, než typ transakce dovoluje.");
    }

    private static string? Optional(string column)
    {
        return column.Length == 0 ? null : column;
    }

    private static decimal? Number(int line, string column, string name)
    {
        if (column.Length == 0)
            return null;

        // Thousands are separated by a no-break space.
        var normalized = column
            .Replace(' ', ' ')
            .Replace(' ', ' ');

        if (!decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, CzechNumbers, out var number))
            throw new PortuFormatException(line, $"{name} není číslo.");

        if (Math.Abs(number) >= MaxNumber)
            throw new PortuFormatException(line, $"{name} je příliš velké číslo.");

        if (number.Scale > MaxPlaces && number != Math.Round(number, MaxPlaces, MidpointRounding.ToZero))
            throw new PortuFormatException(line, string.Create(CultureInfo.InvariantCulture, $"{name} má víc než {MaxPlaces} desetinných míst."));

        return number;
    }

    /// <summary>
    /// The kind of a row and the other portfolio of a transfer.
    /// </summary>
    private readonly record struct RowKind(TransactionKind Kind, string? Counterparty);
}
