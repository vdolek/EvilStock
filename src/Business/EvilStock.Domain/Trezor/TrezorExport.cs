using EvilBrains.EvilStock.Domain.Csv;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Trezor;

/// <summary>
/// The export of one account from Trezor Suite: comma separated, a cell with a comma in quotes, numbers with a decimal
/// point and the time as Unix seconds. The date, the time and the fiat value follow the computer's language and are not
/// read.
/// </summary>
public static class TrezorExport
{
    public const string Header = "Timestamp,Date,Time,Type,Transaction ID,Fee,Fee unit,Address,Label,Amount,Amount unit,Fiat (CZK),Other";

    public const int MaxRows = 20_000;

    private const int LineMaxLength = 2_000;

    private const int MaxPlaces = 18;

    private const int TransactionIdMaxLength = 128;

    private const int UnitMaxLength = 32;

    private const int AddressMaxLength = 128;

    // A quantity bounded so it keeps its 18 places within a decimal.
    private const decimal MaxNumber = 1e10m;

    private static readonly string[] HeaderColumns = Header.Split(',');

    private static readonly Dictionary<string, TrezorRowType> Types = new(StringComparer.Ordinal)
    {
        ["RECV"] = TrezorRowType.Received,
        ["SENT"] = TrezorRowType.Sent,
        ["SELF"] = TrezorRowType.Self,
        ["CONTRACT"] = TrezorRowType.Contract,
        ["FAILED"] = TrezorRowType.Failed,
    };

    /// <summary>
    /// The names of the columns of a row, in order.
    /// </summary>
    public static IReadOnlyList<string> Columns => HeaderColumns;

    /// <summary>
    /// Every row, or a <see cref="TrezorFormatException"/> naming the first row the import does not understand; a day
    /// outside <paramref name="firstDay"/> to <paramref name="lastDay"/> is one.
    /// </summary>
    public static IReadOnlyList<TrezorRow> Parse(string text, DateOnly firstDay, DateOnly lastDay)
    {
        var lines = text
            .TrimStart('﻿')
            .Split('\n')
            .Select(static line => line.TrimEnd('\r'))
            .ToList();

        if (!string.Equals(lines[0], Header, StringComparison.Ordinal))
            throw new TrezorFormatException(1, "Hlavička neodpovídá exportu transakcí z Trezor Suite.");

        if (lines.Count > MaxRows + 2)
            throw new TrezorFormatException(MaxRows + 2, string.Create(CultureInfo.InvariantCulture, $"Soubor má víc než {MaxRows} řádků."));

        var rows = new List<TrezorRow>();

        for (var index = 1; index < lines.Count; index++)
        {
            if (lines[index].Length == 0)
                continue;

            if (lines[index].Length > LineMaxLength)
                throw new TrezorFormatException(index + 1, string.Create(CultureInfo.InvariantCulture, $"Řádek je delší než {LineMaxLength} znaků."));

            if (lines[index].Any(char.IsControl))
                throw new TrezorFormatException(index + 1, "Řádek obsahuje řídicí znak.");

            var row = Row(index + 1, lines[index]);

            if (row.Day < firstDay || row.Day > lastDay)
                throw new TrezorFormatException(row.Line, "Datum je před rokem 2000 nebo v budoucnosti.");

            rows.Add(row);
        }

        return rows;
    }

    private static TrezorRow Row(int line, string text)
    {
        var columns = CsvLine.CellsOrDefault(text) ?? throw new TrezorFormatException(line, "Uvozovky nejsou uzavřené.");

        if (columns.Count != HeaderColumns.Length)
            throw new TrezorFormatException(line, string.Create(CultureInfo.InvariantCulture, $"Řádek nemá {HeaderColumns.Length} sloupců."));

        if (!long.TryParse(columns[0], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds > DateTimeOffset.MaxValue.ToUnixTimeSeconds())
            throw new TrezorFormatException(line, "Časové razítko není unixový čas.");

        if (!Types.TryGetValue(columns[3], out var type))
            throw new TrezorFormatException(line, "Neznámý typ transakce.");

        var transactionId = columns[4];

        if (transactionId.Length is 0 or > TransactionIdMaxLength || !transactionId.All(char.IsAsciiLetterOrDigit))
            throw new TrezorFormatException(line, "Chybí identifikátor transakce.");

        var fee = Number(line, columns[5], "Poplatek");
        var amount = Number(line, columns[9], "Množství");

        if (fee > 0 && !Unit(columns[6]))
            throw new TrezorFormatException(line, "Poplatek nemá jednotku.");

        if (amount > 0 && !Unit(columns[10]))
            throw new TrezorFormatException(line, "Množství nemá jednotku.");

        if (columns[7].Length > AddressMaxLength)
            throw new TrezorFormatException(line, "Adresa je delší než 128 znaků.");

        var day = PragueCalendar.Day(DateTimeOffset.FromUnixTimeSeconds(seconds));

        return new TrezorRow(line, day, type, transactionId, fee, columns[6], columns[7], amount, columns[10], columns);
    }

    private static decimal Number(int line, string cell, string name)
    {
        if (cell.Length == 0)
            return 0;

        if (!decimal.TryParse(cell, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) || number >= MaxNumber)
            throw new TrezorFormatException(line, $"{name} není nezáporné číslo s desetinnou tečkou menší než 10 miliard.");

        if (number.Scale > MaxPlaces && number != Math.Round(number, MaxPlaces, MidpointRounding.ToZero))
            throw new TrezorFormatException(line, string.Create(CultureInfo.InvariantCulture, $"{name} má víc než {MaxPlaces} desetinných míst."));

        return number;
    }

    private static bool Unit(string unit)
    {
        return unit.Length is > 0 and <= UnitMaxLength;
    }
}
