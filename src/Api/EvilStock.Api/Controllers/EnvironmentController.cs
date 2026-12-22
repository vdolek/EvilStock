using EvilBrains.EvilStock.Api.Contract.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

namespace EvilBrains.EvilStock.Api.Controllers;

[ApiController]
[Route("api/environment")]
public class EnvironmentController : ControllerBase
{
    [HttpGet("")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public ActionResult<EnvironmentItem> GetEnvironment([FromServices] IHostEnvironment environment)
    {
        return new EnvironmentItem { Name = environment.EnvironmentName, IsProduction = environment.IsProduction() };
    }
}
