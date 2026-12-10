namespace EvilBrains.EvilStock.Business.AnyCoin;

/// <summary>
/// The file was refused whole for the first row the import does not understand; line 1 is the header.
/// </summary>
public sealed record AnyCoinImportRejection(int Line, string Reason);
