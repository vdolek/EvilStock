using System.ComponentModel.DataAnnotations;

namespace EvilBrains.EvilStock.Api.Contract.Tags;

public sealed record TagUpdate
{
    [Required(AllowEmptyStrings = true)]
    public required string Name { get; init; }
}
