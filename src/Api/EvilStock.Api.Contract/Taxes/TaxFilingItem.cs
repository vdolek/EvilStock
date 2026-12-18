using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Api.Contract.Taxes;

/// <summary>
/// A value for the return in whole korunas: the attachment, the row (a letter of the § 10 table for its kinds) and the
/// line it fills.
/// </summary>
public sealed record TaxFilingItem
{
    public required TaxFilingLine Line { get; init; }

    public required int Attachment { get; init; }

    public required string Row { get; init; }

    public required decimal Value { get; init; }
}
