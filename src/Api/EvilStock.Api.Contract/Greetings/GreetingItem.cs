namespace EvilBrains.EvilStock.Api.Contract.Greetings;

public sealed record GreetingItem
{
    public required Guid Id { get; init; }

    public required string Text { get; init; }

    public required DateTime Created { get; init; }
}
