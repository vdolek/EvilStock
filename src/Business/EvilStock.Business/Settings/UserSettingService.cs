using EvilBrains.EvilStock.Api.Contract.Settings;

namespace EvilBrains.EvilStock.Business.Settings;

internal sealed class UserSettingService(IUserSettingStore store) : IUserSettingService
{
    public async Task<UserSettingsItem> GetSettings(CancellationToken token)
    {
        var privacy = await store.Find(UserSettingKeys.Privacy, token);

        return new UserSettingsItem { Privacy = privacy?.Value };
    }

    public async Task SavePrivacy(PrivacySave request, CancellationToken token)
    {
        await store.Write(UserSettingKeys.Privacy, request.Mode, token);
    }
}
