namespace EvilBrains.EvilStock.Business.Taxes;

/// <summary>
/// An exported file with its name and media type.
/// </summary>
public sealed record TaxExportFile(string FileName, string ContentType, byte[] Content);
