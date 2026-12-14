using EvilBrains.EvilStock.Domain.Csv;

namespace EvilBrains.EvilStock.Domain.AnyCoin;

/// <summary>
/// The export of AnyCoin orders: comma separated, numbers with a decimal point, the time in Prague. Only purchases for
/// koruna are understood.
/// </summary>
public static class AnyCoinExport
{
    public const string Header = "UID,DATE,SYMBOL,ACTION,QUANTY,PRICE,FEE,FEE_CURRENCY,REBATE,REBATE_CURRENCY,ADDRESS_FROM,ADDRESS_TO";

    public const int MaxRows = 20_000;

    private const int UidMaxLength = 64;

    private const int CoinMaxLength = 16;

    private const int LineMaxLength = 2_000;

    private const int MaxPlaces = 18;

    // A quantity and a price bounded so the payment keeps its places within a decimal.
    private const decimal MaxNumber = 1e10m;

    private static readonly string[] HeaderColumns = Header.Split(',');

    /// <summary>
    /// The names of the columns of a row, in order.
    /// </summary>
    public static IReadOnlyList<string> Columns => HeaderColumns;

    /// <summary>
    /// Every purchase, or an <see cref="AnyCoinFormatException"/> naming the first row the import does not understand;
    /// a day outside <paramref name="firstDay"/> to <paramref name="lastDay"/> and a repeated identifier are ones.
    /// </summary>
    public static IReadOnlyList<AnyCoinRow> Parse(string text, DateOnly firstDay, DateOnly lastDay)
    {
        var lines = text
            .TrimStart('﻿')
            .Split('\n')
            .Select(static line => line.TrimEnd('\r'))
            .ToList();

        if (!string.Equals(lines[0], Header, StringComparison.Ordinal))
            throw new AnyCoinFormatException(1, "Hlavička neodpovídá exportu obchodů z AnyCoinu.");

        if (lines.Count > MaxRows + 2)
            throw new AnyCoinFormatException(MaxRows + 2, string.Create(CultureInfo.InvariantCulture, $"Soubor má víc než {MaxRows} řádků."));

        var rows = new List<AnyCoinRow>();
        var uids = new HashSet<string>(StringComparer.Ordinal);

        for (var index = 1; index < lines.Count; index++)
        {
            var line = index + 1;

            if (lines[index].Length == 0)
                continue;

            if (lines[index].Length > LineMaxLength)
                throw new AnyCoinFormatException(line, string.Create(CultureInfo.InvariantCulture, $"Řádek je delší než {LineMaxLength} znaků."));

            if (lines[index].Any(char.IsControl))
                throw new AnyCoinFormatException(line, "Řádek obsahuje řídicí znak.");

            var row = Read(line, CsvLine.CellsOrDefault(lines[index]) ?? throw new AnyCoinFormatException(line, "Uvozovky nejsou uzavřené."));

            if (row.Day < firstDay || row.Day > lastDay)
                throw new AnyCoinFormatException(line, "Datum je před rokem 2000 nebo v budoucnosti.");

            if (!uids.Add(row.Uid))
                throw new AnyCoinFormatException(line, "Identifikátor obchodu se opakuje.");

            rows.Add(row);
        }

        return rows;
    }

    /// <summary>
    /// The purchase of a row's cells, or an <see cref="AnyCoinFormatException"/> where the import does not understand it.
    /// </summary>
    public static AnyCoinRow Read(int line, IReadOnlyList<string> columns)
    {
        if (columns.Count != HeaderColumns.Length)
            throw new AnyCoinFormatException(line, string.Create(CultureInfo.InvariantCulture, $"Řádek nemá {HeaderColumns.Length} sloupců."));

        var uid = columns[0];

        if (uid.Length is 0 or > UidMaxLength || !uid.All(static character => char.IsAsciiLetterOrDigit(character) || character == '-'))
            throw new AnyCoinFormatException(line, "Chybí identifikátor obchodu.");

        if (!DateTime.TryParseExact(columns[1], "d. M. yyyy H:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            throw new AnyCoinFormatException(line, "Datum není ve tvaru „5. 9. 2025 14:03:12“.");

        if (!string.Equals(columns[3], "BUY", StringComparison.Ordinal))
            throw new AnyCoinFormatException(line, "Řádek není nákup.");

        var pair = columns[2].Split('/');

        if (pair is not [var coin, "CZK"] || coin.Length is 0 or > CoinMaxLength || !coin.All(char.IsAsciiLetterOrDigit))
            throw new AnyCoinFormatException(line, "Pár není mince za CZK.");

        // A fee or a rebate would change what was paid.
        if (columns.Skip(6).Take(4).Any(static cell => cell.Length > 0))
            throw new AnyCoinFormatException(line, "Obchod s poplatkem nebo slevou není podporovaný.");

        var quantity = Number(line, columns[4], "Množství");
        var price = Number(line, columns[5], "Cena");
        var paid = Math.Round(quantity * price, 2, MidpointRounding.AwayFromZero);

        if (paid >= MaxNumber)
            throw new AnyCoinFormatException(line, "Zaplacená částka není menší než 10 miliard.");

        return new AnyCoinRow(line, uid, DateOnly.FromDateTime(time), coin, quantity, paid, columns);
    }

    private static decimal Number(int line, string cell, string name)
    {
        if (!decimal.TryParse(cell, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) || number is <= 0 or >= MaxNumber)
            throw new AnyCoinFormatException(line, $"{name} není kladné číslo s desetinnou tečkou menší než 10 miliard.");

        if (number.Scale > MaxPlaces && number != Math.Round(number, MaxPlaces, MidpointRounding.ToZero))
            throw new AnyCoinFormatException(line, string.Create(CultureInfo.InvariantCulture, $"{name} má víc než {MaxPlaces} desetinných míst."));

        return number;
    }
}
