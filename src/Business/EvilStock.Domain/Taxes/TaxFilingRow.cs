namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// A value for the return, in whole korunas: the attachment, the row (a letter of the § 10 table for its kinds), the
/// line it fills and the code of its kind's column 5, `z` for income from a source abroad.
/// </summary>
public sealed record TaxFilingRow(TaxFilingLine Line, int Attachment, string Row, decimal Value, string? Code);
