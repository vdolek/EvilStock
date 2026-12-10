using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

/// <summary>
/// The upload of exports from Trezor Suite, one file an account.
/// </summary>
public sealed record TrezorImportForm
{
    [FromForm(Name = "files")]
    public required IReadOnlyList<IFormFile> Files { get; init; }
}
