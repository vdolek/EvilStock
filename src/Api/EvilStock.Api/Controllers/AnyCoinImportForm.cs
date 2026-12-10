using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

/// <summary>
/// The upload of an AnyCoin export.
/// </summary>
public sealed record AnyCoinImportForm
{
    [FromForm(Name = "file")]
    public required IFormFile File { get; init; }
}
