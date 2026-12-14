using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilStock.Api.Contract.Tags;

public sealed record TagCreate
{
    [Required(AllowEmptyStrings = true)]
    public required string Name { get; init; }
}
