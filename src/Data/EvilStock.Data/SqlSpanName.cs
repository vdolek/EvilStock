using System.Text.RegularExpressions;
using Npgsql;

namespace EvilBrains.EvilStock.Data;

/// <summary>
/// Names the span of a command by its operation and its first table, never by its values.
/// </summary>
internal static partial class SqlSpanName
{
    private const string Fallback = "postgresql";

    public static string Of(string? sql)
    {
        if (string.IsNullOrWhiteSpace(sql))
            return Fallback;

        try
        {
            var operation = Operation.Match(sql);

            if (!operation.Success)
                return Fallback;

            var table = Table.Match(sql);
            var name = operation.Groups["operation"].Value.ToUpperInvariant();

            return table.Success ? $"{name} {table.Groups["table"].Value}" : name;
        }
        catch (RegexMatchTimeoutException)
        {
            return Fallback;
        }
    }

    public static string Of(NpgsqlBatch batch)
    {
        var names = new List<string>();

        foreach (var command in batch.BatchCommands)
        {
            var name = Of(command.CommandText);

            if (!names.Contains(name, StringComparer.Ordinal))
                names.Add(name);
        }

        return names.Count == 0 ? Fallback : string.Join(", ", names);
    }

    [GeneratedRegex(@"\A(?>\s+|--[^\n]*\n|/\*.*?\*/)*(?<operation>[A-Za-z]+)", RegexOptions.Singleline | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 100)]
    private static partial Regex Operation { get; }

    [GeneratedRegex(@"\b(FROM|INTO|UPDATE|JOIN)\s+""(?<table>[A-Za-z_][A-Za-z0-9_]{0,62})""", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 100)]
    private static partial Regex Table { get; }
}
