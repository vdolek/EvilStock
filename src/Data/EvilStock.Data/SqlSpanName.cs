using System.Text.RegularExpressions;
using Npgsql;

namespace EvilBrains.EvilStock.Data;

/// <summary>
/// Names the span of a command by its operation and its first table, with the schema where the command names it, and
/// never by a literal or a comment.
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
            // A quoted name may hold what looks like a literal or a comment, so it is matched too and kept.
            sql = LiteralCommentOrName.Replace(sql, static match => match.Value[0] == '"' ? match.Value : " ");

            var operation = Operation.Match(sql);

            if (!operation.Success)
                return Fallback;

            var table = Table.Match(sql);
            var name = operation.Groups["operation"].Value.ToUpperInvariant();

            if (!table.Success)
                return name;

            var schema = table.Groups["schema"];

            return schema.Success ? $"{name} {schema.Value}.{table.Groups["table"].Value}" : $"{name} {table.Groups["table"].Value}";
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

    // A quoted name, an escaped string, a string, a dollar-quoted string, a line comment and a block comment, which
    // nests. One without its end runs to the end of the command.
    [GeneratedRegex(
        """
        "(?:[^"]|"")*(?:"|\z)
        | \b[eE]'(?:[^'\\]|\\.|'')*(?:'|\z)
        | '(?:[^']|'')*(?:'|\z)
        | (?<![A-Za-z0-9_$])\$(?<tag>(?:[A-Za-z_][A-Za-z0-9_]*)?)\$.*?(?:\$\k<tag>\$|\z)
        | --[^\n]*
        | /\*(?>/\*(?<depth>)|\*/(?<-depth>)|(?!/\*|\*/).)*(?:\*/|\z)
        """,
        RegexOptions.Singleline | RegexOptions.ExplicitCapture | RegexOptions.IgnorePatternWhitespace,
        matchTimeoutMilliseconds: 100)]
    private static partial Regex LiteralCommentOrName { get; }

    [GeneratedRegex(@"\A\s*(?<operation>[A-Za-z]+)", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 100)]
    private static partial Regex Operation { get; }

    [GeneratedRegex(@"\b(FROM|INTO|UPDATE|JOIN)\s+(""(?<schema>[A-Za-z_][A-Za-z0-9_]{0,62})""\.)?""(?<table>[A-Za-z_][A-Za-z0-9_]{0,62})""", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 100)]
    private static partial Regex Table { get; }
}
