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
    /// Every setting of the user.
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

    /// <summary>
    /// Saves the assumptions the projection's prior comes from.
    /// </summary>
    [HttpPut("projection")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public async Task<ActionResult> SaveProjection([FromServices] IUserSettingService settings, [FromBody] ProjectionAssumptionsItem request, CancellationToken token)
    {
        if (await settings.SaveProjection(request, token))
            return this.NoContent();

        this.ModelState.AddModelError("", "An assumption lies out of its limits.");

        return this.ValidationProblem(this.ModelState);
    }

    /// <summary>
    /// Returns the projection assumptions to their defaults.
    /// </summary>
    [HttpDelete("projection")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> ResetProjection([FromServices] IUserSettingService settings, CancellationToken token)
    {
        await settings.ResetProjection(token);

        return this.NoContent();
    }
}
