using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilStock.Domain.Settings;

namespace EvilBrains.EvilStock.Api.Contract.Settings;

public sealed record PrivacySave
{
    [EnumDataType(typeof(PrivacyMode))]
    public required PrivacyMode Mode { get; init; }
}
