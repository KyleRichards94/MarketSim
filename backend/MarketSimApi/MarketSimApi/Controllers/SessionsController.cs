using MarketSimApi.Application.Features.Sessions.Start;
using MarketSimApi.Extensions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SessionsController(ISender sender) : ControllerBase
{
    #region - - - Fields - - -

    private readonly ISender Sender = sender;

    #endregion

    #region - - - Methods - - -

    [HttpPost]
    public async Task<ActionResult<StartSessionResponse>> Start(CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new StartSessionInputPort(), ct);

        return _Result.ToActionResult();
    }

    [HttpGet]
    public async Task<ActionResult<StartSessionResponse>> Join([FromRoute] Guid sessionId, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new StartSessionInputPort(), ct);

        return _Result.ToActionResult();
    }

    #endregion
}
