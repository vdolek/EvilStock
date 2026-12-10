using System.Text;

namespace EvilBrains.EvilStock.Domain.Csv;

/// <summary>
/// A line of a comma-separated file; a cell in quotes may hold a comma and a doubled quote.
/// </summary>
public static class CsvLine
{
    /// <summary>
    /// The cells of the line; <see langword="null"/> where a quote is not closed.
    /// </summary>
    public static List<string>? CellsOrDefault(string text)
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
            return null;

        cells.Add(cell.ToString());

        return cells;
    }
}
