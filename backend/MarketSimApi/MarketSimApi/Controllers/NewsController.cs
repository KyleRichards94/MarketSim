using MarketSimApi.Application.Features.News;
using MarketSimApi.Application.Features.News.Create;
using MarketSimApi.Application.Features.News.Delete;
using MarketSimApi.Application.Features.News.Get;
using MarketSimApi.Application.Features.News.Update;
using MarketSimApi.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Controllers;

// CRUD over the hand-authored news-shock catalogue. Later this becomes the shock portal /
// AI-generation surface, but the endpoints and row shape stay the same.
// Admin-only: the catalogue is a determinism input — an edit re-fingerprints every scenario.
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/[controller]")]
public class NewsController(ISender sender) : ControllerBase
{
    #region - - - Fields - - -

    private readonly ISender Sender = sender;

    #endregion

    #region - - - Methods - - -

    [HttpPost]
    public async Task<ActionResult> Create([FromBody] UpsertNewsEvent request, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new CreateNewsEventInputPort(request), ct);
        return _Result.ToActionResult();
    }

    // GET /api/news           -> whole catalogue
    // GET /api/news/{id}      -> one event
    // GET /api/news?sector=.. -> all events in a sector
    [HttpGet("{id:guid?}")]
    public async Task<ActionResult<GetNewsEventsResponse>> Get(Guid? id, [FromQuery] string? sector, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new GetNewsEventsInputPort(id, sector), ct);
        return _Result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpsertNewsEvent request, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new UpdateNewsEventInputPort(id, request), ct);
        return _Result.ToActionResult();
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new DeleteNewsEventInputPort(id), ct);
        return _Result.ToActionResult();
    }

    #endregion
}
