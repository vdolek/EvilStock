namespace EvilBrains.EvilStock.Domain.Revolut;

/// <summary>
/// A row of a Revolut statement that the import does not understand; line 1 is the header.
/// </summary>
public sealed class RevolutFormatException : Exception
{
    public RevolutFormatException()
    { }

    public RevolutFormatException(string message)
        : base(message)
    { }

    public RevolutFormatException(string message, Exception innerException)
        : base(message, innerException)
    { }

    public RevolutFormatException(int line, string reason)
        : base(string.Create(CultureInfo.InvariantCulture, $"Line {line}: {reason}"))
    {
        this.Line = line;
        this.Reason = reason;
    }

    public int Line { get; }

    public string Reason { get; } = "";
}
