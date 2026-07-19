using MarketSimApi.Application.Features.Sessions.Definitions;
using MarketSimApi.Application.Features.Sessions.Join;
using MarketSimApi.Application.Features.Sessions.Leaderboard;
using MarketSimApi.Application.Features.Sessions.Start;
using MarketSimApi.Application.Sessions;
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

    // Start a run. Body is optional: no definition id = ad-hoc free play; a definition id starts
    // that game-type (seeded challenge, locked speed, tick budget, ...).
    [HttpPost]
    public async Task<ActionResult<StartSessionResponse>> Start([FromBody] StartSessionRequest? request, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new StartSessionInputPort(request?.DefinitionID, this.User.TryGetCallerUserId()), ct);

        return _Result.ToActionResult();
    }

    [HttpPost("join/{sessionId:guid}")]
    public async Task<ActionResult<SessionRun>> Join(Guid sessionId, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new JoinSessionInputPort(sessionId, this.User.TryGetCallerUserId()), ct);

        return _Result.ToActionResult();
    }

    // The available game-types (free play + seeded challenges), including each seeded challenge's
    // baseline digest so a client or test can verify the market it received.
    [HttpGet("definitions")]
    public async Task<ActionResult<GetSessionDefinitionsResponse>> Definitions(CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new GetSessionDefinitionsInputPort(), ct);

        return _Result.ToActionResult();
    }

    // A published game-type's board: best finalized run per user. Anonymous — the lobby shows it.
    [HttpGet("definitions/{id:guid}/leaderboard")]
    public async Task<ActionResult<LeaderboardResponse>> Leaderboard(Guid id, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new GetLeaderboardInputPort(id), ct);

        return _Result.ToActionResult();
    }

    #endregion

    #region - - - Nested Types - - -

    public sealed record StartSessionRequest(Guid? DefinitionID);

    #endregion
}
