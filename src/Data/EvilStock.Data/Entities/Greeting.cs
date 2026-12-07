using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Greetings;

namespace EvilBrains.EvilStock.Data.Entities;

public sealed record Greeting
{
    [Key]
    public Guid Id { get; init; }

    [MaxLength(GreetingText.MaxLength)]
    public required string Text { get; init; }

    public DateTime Created { get; init; }
}
