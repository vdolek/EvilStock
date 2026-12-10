using System.Security.Cryptography;
using System.Text;

namespace EvilBrains.EvilStock.Domain.Revolut;

/// <summary>
/// The statement of a Revolut crypto account: comma separated, a cell with a comma in quotes, English numbers and dates.
/// </summary>
public static class RevolutStatement
{
    public const string Header = "Symbol,Type,Quantity,Price,Value,Fees,Date";

    public const int MaxRows = 20_000;

    public const int MaxCoins = 1_000;

    private const int CoinMaxLength = 16;

    private const int QuantityMaxPlaces = 8;

    // Numbers and the price of a value over a quantity bounded so a holding's value stays within a decimal.
    private const decimal MaxNumber = 1e12m;

    private const decimal MaxPrice = 1e9m;

    private static readonly string[] HeaderColumns = Header.Split(',');

    private static readonly Dictionary<string, RevolutRowType> Types = new(StringComparer.Ordinal)
    {
        ["Buy"] = RevolutRowType.Buy,
        ["Sell"] = RevolutRowType.Sell,
        ["Send"] = RevolutRowType.Send,
        ["Stake"] = RevolutRowType.Stake,
        ["Unstake"] = RevolutRowType.Unstake,
        ["Staking reward"] = RevolutRowType.StakingReward,
        ["Learn reward"] = RevolutRowType.LearnReward,
    };

    /// <summary>
    /// The names of the columns of a row, in order.
    /// </summary>
    public static IReadOnlyList<string> Columns => HeaderColumns;

    /// <summary>
    /// Every row, or a <see cref="RevolutFormatException"/> naming the first row the import does not understand; a
    /// day outside <paramref name="firstDay"/> to <paramref name="lastDay"/> is one.
    /// </summary>
    public static IReadOnlyList<RevolutRow> Parse(string text, DateOnly firstDay, DateOnly lastDay)
    {
        var lines = text
            .TrimStart('﻿')
            .Split('\n')
            .Select(static line => line.TrimEnd('\r'))
            .ToList();

        if (!string.Equals(lines[0], Header, StringComparison.Ordinal))
            throw new RevolutFormatException(1, "Hlavička neodpovídá výpisu kryptoměn z Revolutu.");

        if (lines.Count > MaxRows + 2)
            throw new RevolutFormatException(MaxRows + 2, string.Create(CultureInfo.InvariantCulture, $"Soubor má víc než {MaxRows} řádků."));

        var rows = new List<RevolutRow>();
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var index = 1; index < lines.Count; index++)
        {
            if (lines[index].Length == 0)
                continue;

            if (lines[index].Any(char.IsControl))
                throw new RevolutFormatException(index + 1, "Řádek obsahuje řídicí znak.");

            var row = Row(index + 1, lines[index]);

            if (row.Day < firstDay || row.Day > lastDay)
                throw new RevolutFormatException(row.Line, "Datum je před rokem 2000 nebo v budoucnosti.");

            // Identical rows are told apart by their order.
            var identity = string.Create(CultureInfo.InvariantCulture, $"{RevolutBooking.AssetSymbol(row.Coin)}|{row.Type}|{row.Time:O}|{row.Quantity:0.############################}");
            var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity)))[..32];
            var ordinal = seen.GetValueOrDefault(hash);

            seen[hash] = ordinal + 1;
            rows.Add(row with { Key = string.Create(CultureInfo.InvariantCulture, $"{hash}-{ordinal}") });
        }

        if (rows.DistinctBy(static row => row.Coin, StringComparer.Ordinal).Skip(MaxCoins).FirstOrDefault() is { } extra)
            throw new RevolutFormatException(extra.Line, string.Create(CultureInfo.InvariantCulture, $"Soubor má víc než {MaxCoins} různých mincí."));

        return rows;
    }

    private static RevolutRow Row(int line, string text)
    {
        var columns = Cells(line, text);

        if (columns.Count != HeaderColumns.Length)
            throw new RevolutFormatException(line, "Řádek nemá 7 sloupců.");

        var coin = columns[0];

        if (coin.Length is 0 or > CoinMaxLength || !coin.All(char.IsAsciiLetterOrDigit))
            throw new RevolutFormatException(line, "Symbol není zkratka mince.");

        if (!Types.TryGetValue(columns[1], out var type))
            throw new RevolutFormatException(line, "Neznámý typ řádku.");

        if (!decimal.TryParse(columns[2], NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var quantity) || quantity is <= 0 or >= MaxNumber)
            throw new RevolutFormatException(line, "Množství není kladné číslo.");

        if (quantity.Scale > QuantityMaxPlaces && quantity != Math.Round(quantity, QuantityMaxPlaces, MidpointRounding.ToZero))
            throw new RevolutFormatException(line, string.Create(CultureInfo.InvariantCulture, $"Množství má víc než {QuantityMaxPlaces} desetinných míst."));

        // The price is rounded to hundredths; the value over the quantity is the price.
        _ = Money(line, columns[3], "Cena");
        var value = Money(line, columns[4], "Hodnota");
        var fees = Money(line, columns[5], "Poplatek");

        // Any space before AM or PM; Revolut writes a narrow no-break one.
        var date = columns[6]
            .Replace(' ', ' ')
            .Replace(' ', ' ');

        if (!DateTime.TryParseExact(date, "MMM d, yyyy, h:mm:ss tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new RevolutFormatException(line, "Datum není ve tvaru „Jan 3, 2024, 6:55:45 PM“.");

        var row = new RevolutRow(line, coin, type, quantity, value, fees, time, columns, Key: "");

        Validate(row);

        return row;
    }

    /// <summary>
    /// A trade, and a send with a fee, has its value and fee in one currency and a fee below the value.
    /// </summary>
    private static void Validate(RevolutRow row)
    {
        var charged = row.Type is RevolutRowType.Buy or RevolutRowType.Sell || (row.Type == RevolutRowType.Send && row.Fees is { Amount: > 0 });

        if (charged && (row.Value is not { Amount: > 0 } value || row.Fees is not { Amount: >= 0 } fees || !string.Equals(value.Currency, fees.Currency, StringComparison.Ordinal) || fees.Amount >= value.Amount))
            throw new RevolutFormatException(row.Line, "Obchod nebo odeslání s poplatkem nemá kladnou hodnotu a menší poplatek v jedné měně.");

        if (row.Value is { } worth && worth.Amount / row.Quantity > MaxPrice)
            throw new RevolutFormatException(row.Line, "Cena mince je vyšší než miliarda.");
    }

    private static RevolutMoney? Money(int line, string cell, string name)
    {
        if (cell.Length == 0)
            return null;

        var parts = cell.Split(' ');

        if (parts is not [var number, var currency] || currency is not { Length: 3 } || !currency.All(char.IsAsciiLetterUpper))
            throw new RevolutFormatException(line, $"{name} není částka s kódem měny.");

        if (!decimal.TryParse(number, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var amount) || amount >= MaxNumber)
            throw new RevolutFormatException(line, $"{name} není nezáporné číslo.");

        return new RevolutMoney(amount, currency);
    }

    /// <summary>
    /// The cells of a line; a cell in quotes may hold a comma and a doubled quote.
    /// </summary>
    private static List<string> Cells(int line, string text)
    {
        var cells = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;

        for (var index = 0; index < text.Length; index++)
        {
            var character = text[index];

            if (quoted && character == '"' && index + 1 < text.Length && text[index + 1] == '"')
            {
                cell.Append('"');
                index++;
            }
            else if (character == '"' && (quoted || cell.Length == 0))
            {
                quoted = !quoted;
            }
            else if (character == ',' && !quoted)
            {
                cells.Add(cell.ToString());
                cell.Clear();
            }
            else
            {
                cell.Append(character);
            }
        }

        if (quoted)
            throw new RevolutFormatException(line, "Uvozovky nejsou uzavřené.");

        cells.Add(cell.ToString());

        return cells;
    }
}
