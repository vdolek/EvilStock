using System.Text.Json;

namespace EvilBrains.EvilStock.Business.Prices;

/// <summary>
/// An answer missing a property its type requires fails to deserialize.
/// </summary>
internal static class SourceJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };
}
