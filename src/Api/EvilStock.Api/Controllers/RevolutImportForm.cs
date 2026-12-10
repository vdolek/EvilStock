using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

/// <summary>
/// The upload of a Revolut crypto statement.
/// </summary>
public sealed record RevolutImportForm
{
    [FromForm(Name = "file")]
    public required IFormFile File { get; init; }
}
