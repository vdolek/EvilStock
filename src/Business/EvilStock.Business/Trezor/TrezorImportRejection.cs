namespace EvilBrains.EvilStock.Business.Trezor;

/// <summary>
/// The upload was refused whole for the first row of a file the import does not understand; line 1 is the header.
/// </summary>
public sealed record TrezorImportRejection(string File, int Line, string Reason);
