namespace EvilBrains.EvilStock.Business.Revolut;

/// <summary>
/// The file was refused whole for the first row the import does not understand; line 1 is the header.
/// </summary>
public sealed record RevolutImportRejection(int Line, string Reason);
