using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Greetings;

namespace EvilBrains.EvilStock.Api.Contract.Greetings;

public sealed record GreetingCreate
{
    [Required(AllowEmptyStrings = true)]
    [StringLength(GreetingText.MaxLength)]
    public required string Text { get; init; }
}
