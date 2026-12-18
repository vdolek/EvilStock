namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// A value for the return, in whole korunas: the attachment, the row (a letter of the § 10 table for its kinds) and the
/// line it fills.
/// </summary>
public sealed record TaxFilingRow(TaxFilingLine Line, int Attachment, string Row, decimal Value);
