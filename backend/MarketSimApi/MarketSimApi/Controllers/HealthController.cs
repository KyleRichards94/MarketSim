using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    #region - - - Methods - - -

    [AllowAnonymous]
    [HttpGet]
    public ActionResult<HealthResponse> Get()
        => Ok(new HealthResponse("ok"));

    #endregion

    #region - - - Nested Types - - -

    public sealed record HealthResponse(string Status);

    #endregion
}
