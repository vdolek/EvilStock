using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// A value for the return in whole korunas: the attachment, the row (a letter of the § 10 table for its kinds), the
/// line it fills and the code of the kind's column 5.
/// </summary>
public sealed record TaxFilingItem
{
    public required TaxFilingLine Line { get; init; }

    public required int Attachment { get; init; }

    public required string Row { get; init; }

    public required decimal Value { get; init; }

    /// <summary>
    /// The code of the kind's column 5 in attachment 2: `z` for income from a source abroad.
    /// </summary>
    public string? Code { get; init; }
}
