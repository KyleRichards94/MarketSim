using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Application.Features.Portfolios.GetPortfolioHistory;
using MarketSimApi.Application.Features.Portfolios.GetPortfolioSnapshots;
using MarketSimApi.Application.Features.Portfolios.GetSessionOrders;
using MarketSimApi.Application.Features.Portfolios.GetSessionPortfolio;
using MarketSimApi.Domain.Entities;
using MarketSimApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Controllers;

// Read surface for the caller's OWN portfolios — identity always comes from the bearer token
// uid claim, never from the route, so no user can address another user's account. Live state
// rides the session stream; these endpoints serve the persisted spine and the replay journal.
// Pure load+project reads call repositories directly (no MediatR pass-through).
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PortfoliosController(
    ISessionPortfolioRepository portfolioRepository,
    IPlayerOrderRepository orderRepository) : ControllerBase
{
    #region - - - Fields - - -

    private readonly ISessionPortfolioRepository PortfolioRepository = portfolioRepository;
    private readonly IPlayerOrderRepository OrderRepository = orderRepository;

    #endregion

    #region - - - Methods - - -

    // The caller's portfolio history across every session they have played — newest first.
    [HttpGet]
    public async Task<ActionResult<GetPortfolioHistoryResponse>> History(CancellationToken ct)
    {
        if (this.UnauthorizedWithoutUid<GetPortfolioHistoryResponse>(out var _UserId) is { } _Unauthorized)
            return _Unauthorized;

        var _Rows = await this.PortfolioRepository.HistoryAsync(_UserId, ct);
        return Result.Success(new GetPortfolioHistoryResponse(_Rows)).ToActionResult();
    }

    // The caller's portfolio in one session.
    [HttpGet("session/{sessionId:guid}")]
    public async Task<ActionResult<GetSessionPortfolioResponse>> BySession(Guid sessionId, CancellationToken ct)
    {
        if (this.UnauthorizedWithoutUid<GetSessionPortfolioResponse>(out var _UserId) is { } _Unauthorized)
            return _Unauthorized;

        var _Portfolio = await this.PortfolioRepository.GetAsync(sessionId, _UserId, ct);
        if (_Portfolio is null)
            return Result.Failure<GetSessionPortfolioResponse>(PortfolioNotFound(sessionId)).ToActionResult();

        return Result.Success(ToSessionPortfolio(_Portfolio)).ToActionResult();
    }

    // The tick-stamped snapshot series for the caller's portfolio in one session — the replay reel.
    [HttpGet("session/{sessionId:guid}/snapshots")]
    public async Task<ActionResult<GetPortfolioSnapshotsResponse>> Snapshots(Guid sessionId, CancellationToken ct)
    {
        if (this.UnauthorizedWithoutUid<GetPortfolioSnapshotsResponse>(out var _UserId) is { } _Unauthorized)
            return _Unauthorized;

        var _Portfolio = await this.PortfolioRepository.GetAsync(sessionId, _UserId, ct);
        if (_Portfolio is null)
            return Result.Failure<GetPortfolioSnapshotsResponse>(PortfolioNotFound(sessionId)).ToActionResult();

        var _Snapshots = await this.PortfolioRepository.SnapshotsAsync(_Portfolio.ID, ct);
        var _Bodies = _Snapshots
            .Select(snapshot => new PortfolioSnapshotBody(
                snapshot.TickIndex,
                snapshot.SimTime,
                snapshot.CapturedAt,
                snapshot.Cash,
                snapshot.Equity,
                snapshot.RealizedPnL,
                snapshot.PositionsJson))
            .ToList();

        return Result.Success(new GetPortfolioSnapshotsResponse(_Portfolio.ID, _Portfolio.SessionID, _Bodies)).ToActionResult();
    }

    // The caller's order log for one session — every order they placed, tick-stamped, with
    // its lifecycle outcome. This is the trading audit trail (and the anti-cheat ActionLog).
    [HttpGet("session/{sessionId:guid}/orders")]
    public async Task<ActionResult<GetSessionOrdersResponse>> Orders(Guid sessionId, CancellationToken ct)
    {
        if (this.UnauthorizedWithoutUid<GetSessionOrdersResponse>(out var _UserId) is { } _Unauthorized)
            return _Unauthorized;

        var _Portfolio = await this.PortfolioRepository.GetAsync(sessionId, _UserId, ct);
        if (_Portfolio is null)
            return Result.Failure<GetSessionOrdersResponse>(PortfolioNotFound(sessionId)).ToActionResult();

        var _Orders = await this.OrderRepository.ForPortfolioAsync(_Portfolio.ID, ct);
        var _Bodies = _Orders
            .Select(order => new SessionOrderBody(
                order.ID,
                order.Symbol,
                order.Side.ToString(),
                order.Type.ToString(),
                order.Status.ToString(),
                order.Quantity,
                order.FilledQuantity,
                order.AverageFillPrice,
                order.LimitPrice,
                order.TriggerPrice,
                order.Reason,
                order.PlacedAtTick,
                order.PlacedSimTime,
                order.PlacedAtUtc,
                order.CompletedAtTick,
                order.CompletedSimTime,
                order.CompletedAtUtc))
            .ToList();

        return Result.Success(new GetSessionOrdersResponse(_Portfolio.ID, _Portfolio.SessionID, _Bodies)).ToActionResult();
    }

    #endregion

    #region - - - Helpers - - -

    private static GetSessionPortfolioResponse ToSessionPortfolio(SessionPortfolio portfolio)
        => new(
            portfolio.ID,
            portfolio.SessionID,
            portfolio.StartingCash,
            portfolio.Cash,
            portfolio.RealizedPnL,
            portfolio.CreatedAt);

    private static Error PortfolioNotFound(Guid sessionId)
        => Error.NotFound("portfolio", $"No portfolio exists for session {sessionId} — join the session's stream to open one.");

    #endregion
}
