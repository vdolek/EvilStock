namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// An item of a history the application does not store, with the warning every download repeats.
/// </summary>
public sealed record Trading212Unstored(string RawKey, string Warning);
