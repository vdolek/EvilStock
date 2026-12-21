namespace EvilBrains.EvilStock.Business.Settings;

/// <summary>
/// A setting stored as JSON under <see cref="Name"/>; a missing, unreadable or invalid value reads as
/// <see cref="Default"/>.
/// </summary>
internal sealed record UserSettingKey<T>(string Name, T Default, Func<T, bool> IsValid)
    where T : notnull;
