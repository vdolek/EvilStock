using EvilBrains.EvilStock.Domain.Settings;

namespace EvilBrains.EvilStock.Api.Contract.Settings;

/// <summary>
/// The settings of the user.
/// </summary>
public sealed record UserSettingsItem
{
    /// <summary>
    /// None until the user saves one; the frontend then keeps the mode the device remembers.
    /// </summary>
    public required PrivacyMode? Privacy { get; init; }
}
