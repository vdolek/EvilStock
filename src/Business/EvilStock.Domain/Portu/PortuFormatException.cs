namespace EvilBrains.EvilStock.Domain.Portu;

/// <summary>
/// A row of a Portu export that the import does not understand; line 1 is the header.
/// </summary>
public sealed class PortuFormatException : Exception
{
    public PortuFormatException()
    { }

    public PortuFormatException(string message)
        : base(message)
    { }

    public PortuFormatException(string message, Exception innerException)
        : base(message, innerException)
    { }

    public PortuFormatException(int line, string reason)
        : base(string.Create(CultureInfo.InvariantCulture, $"Line {line}: {reason}"))
    {
        this.Line = line;
        this.Reason = reason;
    }

    public int Line { get; }

    public string Reason { get; } = "";
}
