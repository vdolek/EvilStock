using EvilBrains.EvilStock.Domain.Settings;

namespace EvilBrains.EvilStock.Business.Settings;

/// <summary>
/// Every setting of a user.
/// </summary>
internal static class UserSettingKeys
{
    public static readonly UserSettingKey<PrivacyMode> Privacy = new("privacy", PrivacyMode.Off, static mode => Enum.IsDefined(mode));
}
