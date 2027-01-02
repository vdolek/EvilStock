using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

/// <summary>
/// The upload of a Portu export.
/// </summary>
public sealed record PortuImportForm
{
    [FromForm(Name = "file")]
    public required IFormFile File { get; init; }

    /// <summary>
    /// The user confirmed a file that lacks rows already stored.
    /// </summary>
    [FromForm(Name = "acceptMissing")]
    public bool AcceptMissing { get; init; }
}
