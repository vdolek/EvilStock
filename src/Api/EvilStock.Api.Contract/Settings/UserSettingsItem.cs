using EvilBrains.EvilStock.Domain.Settings;

namespace EvilBrains.EvilStock.Api.Contract.Settings;

/// <summary>
/// The settings of the user; a setting never saved has its default.
/// </summary>
public sealed record UserSettingsItem
{
    public required PrivacyMode Privacy { get; init; }
}
