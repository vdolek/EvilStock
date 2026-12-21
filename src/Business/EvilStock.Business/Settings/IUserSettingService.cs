using EvilBrains.EvilStock.Api.Contract.Settings;

namespace EvilBrains.EvilStock.Business.Settings;

/// <summary>
/// The settings of the user.
/// </summary>
public interface IUserSettingService
{
    public Task<UserSettingsItem> GetSettings(CancellationToken token);

    public Task SavePrivacy(PrivacySave request, CancellationToken token);
}
