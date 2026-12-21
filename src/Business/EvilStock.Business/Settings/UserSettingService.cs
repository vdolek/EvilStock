using EvilBrains.EvilStock.Api.Contract.Settings;

namespace EvilBrains.EvilStock.Business.Settings;

internal sealed class UserSettingService(IUserSettingStore store) : IUserSettingService
{
    public async Task<UserSettingsItem> GetSettings(CancellationToken token)
    {
        return new UserSettingsItem { Privacy = await store.Read(UserSettingKeys.Privacy, token) };
    }

    public async Task SavePrivacy(PrivacySave request, CancellationToken token)
    {
        await store.Write(UserSettingKeys.Privacy, request.Mode, token);
    }
}
