using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

/// <summary>
/// A server error answered on purpose because an outside source is unavailable.
/// </summary>
internal static class SourceProblems
{
    // The client knows it by this type and leaves the message to the page.
    private const string Type = "urn:evilstock:source-unavailable";

    public static ObjectResult SourceUnavailable(this ControllerBase controller, int statusCode, string title)
    {
        return controller.Problem(statusCode: statusCode, title: title, type: Type);
    }
}
