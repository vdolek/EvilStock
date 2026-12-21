namespace EvilBrains.EvilStock.Business.Settings;

/// <summary>
/// The settings of the current user.
/// </summary>
internal interface IUserSettingStore
{
    public Task<T> Read<T>(UserSettingKey<T> key, CancellationToken token)
        where T : notnull;

    /// <summary>
    /// The value, or <see langword="null"/> when none was saved; a saved value the key does not accept reads as the
    /// default.
    /// </summary>
    public Task<SavedSetting<T>?> Find<T>(UserSettingKey<T> key, CancellationToken token)
        where T : notnull;

    /// <summary>
    /// Throws on a value the key does not accept.
    /// </summary>
    public Task Write<T>(UserSettingKey<T> key, T value, CancellationToken token)
        where T : notnull;

    /// <summary>
    /// Forgets the value, so the default applies.
    /// </summary>
    public Task Reset<T>(UserSettingKey<T> key, CancellationToken token)
        where T : notnull;
}
