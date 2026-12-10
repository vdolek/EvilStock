namespace EvilBrains.EvilStock.Domain.AnyCoin;

/// <summary>
/// A row of an AnyCoin export that the import does not understand; line 1 is the header.
/// </summary>
public sealed class AnyCoinFormatException : Exception
{
    public AnyCoinFormatException()
    { }

    public AnyCoinFormatException(string message)
        : base(message)
    { }

    public AnyCoinFormatException(string message, Exception innerException)
        : base(message, innerException)
    { }

    public AnyCoinFormatException(int line, string reason)
        : base(string.Create(CultureInfo.InvariantCulture, $"Line {line}: {reason}"))
    {
        this.Line = line;
        this.Reason = reason;
    }

    public int Line { get; }

    public string Reason { get; } = "";
}
