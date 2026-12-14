using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Tags;

namespace EvilBrains.EvilStock.Api.Contract.Tags;

public sealed record TagUpdate
{
    [Required(AllowEmptyStrings = true)]
    [StringLength(TagName.InputMaxLength)]
    public required string Name { get; init; }
}
