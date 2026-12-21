namespace EvilBrains.EvilStock.Domain.Settings;

/// <summary>
/// How the frontend shows amounts: as they are, blurred, or multiplied by a factor it draws on every load.
/// </summary>
public enum PrivacyMode
{
    Off,

    Blur,

    Sample,
}
