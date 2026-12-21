namespace EvilBrains.EvilStock.Business.Settings;

/// <summary>
/// The value of a setting the user saved.
/// </summary>
internal sealed record SavedSetting<T>(T Value)
    where T : notnull;
