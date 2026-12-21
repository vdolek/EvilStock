using EvilBrains.EvilStock.Api.Contract.Settings;
using EvilBrains.EvilStock.Business.Settings;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/settings")]
public class SettingsController : ControllerBase
{
    /// <summary>
    /// Every setting of the user, a setting never saved with its default.
    /// </summary>
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<UserSettingsItem>> GetSettings([FromServices] IUserSettingService settings, CancellationToken token)
    {
        return this.Ok(await settings.GetSettings(token));
    }

    [HttpPut("privacy")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult> SavePrivacy([FromServices] IUserSettingService settings, [FromBody] PrivacySave request, CancellationToken token)
    {
        await settings.SavePrivacy(request, token);

        return this.NoContent();
    }
}
