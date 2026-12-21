using EvilBrains.EvilStock.Api.Contract.Settings;

namespace EvilBrains.EvilStock.Business.Settings;

/// <summary>
/// The settings of the user.
/// </summary>
public interface IUserSettingService
{
    public Task<UserSettingsItem> GetSettings(CancellationToken token);

    public Task SavePrivacy(PrivacySave request, CancellationToken token);

    /// <summary>
    /// <see langword="false"/> for assumptions out of their limits.
    /// </summary>
    public Task<bool> SaveProjection(ProjectionAssumptionsItem request, CancellationToken token);

    /// <summary>
    /// Returns the projection assumptions to their defaults.
    /// </summary>
    public Task ResetProjection(CancellationToken token);
}
