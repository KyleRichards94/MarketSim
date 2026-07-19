using MarketSimApi.Application.Features.Portfolios.GetPortfolioHistory;
using MarketSimApi.Application.Features.Portfolios.GetPortfolioSnapshots;
using MarketSimApi.Application.Features.Portfolios.GetSessionOrders;
using MarketSimApi.Application.Features.Portfolios.GetSessionPortfolio;
using MarketSimApi.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Controllers;

// Read surface for the caller's OWN portfolios — identity always comes from the bearer token
// uid claim, never from the route, so no user can address another user's account. Live state
// rides the session stream; these endpoints serve the persisted spine and the replay journal.
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PortfoliosController(ISender sender) : ControllerBase
{
    #region - - - Fields - - -

    private readonly ISender Sender = sender;

    #endregion

    #region - - - Methods - - -

    // The caller's portfolio history across every session they have played — newest first.
    [HttpGet]
    public async Task<ActionResult<GetPortfolioHistoryResponse>> History(CancellationToken ct)
    {
        if (this.UnauthorizedWithoutUid<GetPortfolioHistoryResponse>(out var _UserId) is { } _Unauthorized)
            return _Unauthorized;

        var _Result = await this.Sender.Send(new GetPortfolioHistoryInputPort(_UserId), ct);

        return _Result.ToActionResult();
    }

    // The caller's portfolio in one session.
    [HttpGet("session/{sessionId:guid}")]
    public async Task<ActionResult<GetSessionPortfolioResponse>> BySession(Guid sessionId, CancellationToken ct)
    {
        if (this.UnauthorizedWithoutUid<GetSessionPortfolioResponse>(out var _UserId) is { } _Unauthorized)
            return _Unauthorized;

        var _Result = await this.Sender.Send(new GetSessionPortfolioInputPort(_UserId, sessionId), ct);

        return _Result.ToActionResult();
    }

    // The tick-stamped snapshot series for the caller's portfolio in one session — the replay reel.
    [HttpGet("session/{sessionId:guid}/snapshots")]
    public async Task<ActionResult<GetPortfolioSnapshotsResponse>> Snapshots(Guid sessionId, CancellationToken ct)
    {
        if (this.UnauthorizedWithoutUid<GetPortfolioSnapshotsResponse>(out var _UserId) is { } _Unauthorized)
            return _Unauthorized;

        var _Result = await this.Sender.Send(new GetPortfolioSnapshotsInputPort(_UserId, sessionId), ct);

        return _Result.ToActionResult();
    }

    // The caller's order log for one session — every order they placed, tick-stamped, with
    // its lifecycle outcome. This is the trading audit trail (and the anti-cheat ActionLog).
    [HttpGet("session/{sessionId:guid}/orders")]
    public async Task<ActionResult<GetSessionOrdersResponse>> Orders(Guid sessionId, CancellationToken ct)
    {
        if (this.UnauthorizedWithoutUid<GetSessionOrdersResponse>(out var _UserId) is { } _Unauthorized)
            return _Unauthorized;

        var _Result = await this.Sender.Send(new GetSessionOrdersInputPort(_UserId, sessionId), ct);

        return _Result.ToActionResult();
    }

    #endregion
}
