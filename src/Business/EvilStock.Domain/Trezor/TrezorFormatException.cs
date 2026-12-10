namespace EvilBrains.EvilStock.Domain.Trezor;

/// <summary>
/// A row of a Trezor Suite export that the import does not understand; line 1 is the header.
/// </summary>
public sealed class TrezorFormatException : Exception
{
    public TrezorFormatException()
    { }

    public TrezorFormatException(string message)
        : base(message)
    { }

    public TrezorFormatException(string message, Exception innerException)
        : base(message, innerException)
    { }

    public TrezorFormatException(int line, string reason)
        : base(string.Create(CultureInfo.InvariantCulture, $"Line {line}: {reason}"))
    {
        this.Line = line;
        this.Reason = reason;
    }

    public int Line { get; }

    public string Reason { get; } = "";
}
