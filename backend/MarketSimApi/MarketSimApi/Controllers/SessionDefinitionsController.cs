using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Features.Sessions.Definitions;
using MarketSimApi.Application.Features.Sessions.Definitions.Backplate;
using MarketSimApi.Application.Features.Sessions.Definitions.Create;
using MarketSimApi.Application.Features.Sessions.Definitions.Detail;
using MarketSimApi.Application.Features.Sessions.Definitions.Publish;
using MarketSimApi.Application.Features.Sessions.Definitions.Update;
using MarketSimApi.Domain.Entities;
using MarketSimApi.Extensions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Controllers;

// Admin write surface over the game-type catalogue (SessionDefinition rows). Mirrors NewsController:
// a thin controller over MediatR features, gated to admins. The public read of the catalogue stays
// on SessionsController (GET api/sessions/definitions) — players list game-types to play.
[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/[controller]")]
public class SessionDefinitionsController(ISender sender) : ControllerBase
{
    #region - - - Fields - - -

    private readonly ISender Sender = sender;

    #endregion

    #region - - - Methods - - -

    // Author a draft game-type. Returns the new id; publishing (fingerprints + leaderboard) is a
    // separate step. Fixed-seed drafts have a null BaselineDigest until published.
    [HttpPost]
    public async Task<ActionResult<Guid>> Create([FromBody] UpsertSessionDefinitionBody request, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new CreateSessionDefinitionInputPort(
            request.Name, request.Description, request.SeedPolicy, request.FixedSeed,
            request.SimSpanPerTickSeconds, request.StartingCash, request.MaxTradesPerRun,
            request.TickRatePolicy, request.TickRateMs,
            request.DurationPolicy, request.TickBudget, request.SimStartTime, request.UniverseSymbols,
            request.NewsMode, request.NewsSpawnIntervalTicks), ct);

        return _Result.ToActionResult();
    }

    // The admin read of one game-type — includes the authoring inputs (fixed seed, sim start) the
    // public catalogue withholds, so the builder can round-trip an edit without dropping them.
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SessionDefinitionDetailResponse>> Get(Guid id, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new GetSessionDefinitionDetailInputPort(id), ct);

        return _Result.ToActionResult();
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult> Update(Guid id, [FromBody] UpsertSessionDefinitionBody request, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new UpdateSessionDefinitionInputPort(
            id, request.Name, request.Description, request.SeedPolicy, request.FixedSeed,
            request.SimSpanPerTickSeconds, request.StartingCash, request.MaxTradesPerRun,
            request.TickRatePolicy, request.TickRateMs,
            request.DurationPolicy, request.TickBudget, request.SimStartTime, request.UniverseSymbols,
            request.NewsMode, request.NewsSpawnIntervalTicks), ct);

        return _Result.ToActionResult();
    }

    // Attach/replace the game-type's backplate art (multipart "image" part). Cosmetic — allowed on
    // published games; validated by content (magic bytes + size), never by the client's file name.
    [HttpPost("{id:guid}/backplate")]
    [RequestSizeLimit(BackplateRules.MaxBytes + 4096)] // the cap + multipart framing headroom
    public async Task<ActionResult<string>> UploadBackplate(Guid id, IFormFile? image, CancellationToken ct)
    {
        if (image is null || image.Length == 0)
            return BadRequest("Attach the image as a multipart part named 'image'.");

        using var _Buffer = new MemoryStream();
        await image.CopyToAsync(_Buffer, ct);

        var _Result = await this.Sender.Send(new UploadBackplateInputPort(id, _Buffer.ToArray()), ct);

        return _Result.ToActionResult();
    }

    [HttpDelete("{id:guid}/backplate")]
    public async Task<ActionResult> ClearBackplate(Guid id, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new ClearBackplateInputPort(id), ct);

        return _Result.ToActionResult();
    }

    // Serves stored backplate art. Anonymous on purpose: the lobby renders game-type cards before
    // login. Safe because only store-minted refs (guid.ext) resolve — see DiskImageStore.
    [AllowAnonymous]
    [HttpGet("backplates/{imageRef}")]
    [ResponseCache(Duration = 86400)] // refs are immutable (a new upload mints a new ref)
    public async Task<IActionResult> GetBackplate(string imageRef, [FromServices] IImageStore imageStore, CancellationToken ct)
    {
        var _Bytes = await imageStore.ReadAsync(imageRef, ct);

        return _Bytes is null
            ? NotFound()
            : File(_Bytes, BackplateRules.ContentTypeFor(imageRef));
    }

    // Dry-run: compute the baseline digest + a sample opening tape WITHOUT persisting — "this is
    // the exact market players will face" before committing.
    [HttpPost("{id:guid}/preview")]
    public async Task<ActionResult<ScenarioFingerprintResponse>> Preview(Guid id, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new PreviewSessionDefinitionInputPort(id), ct);

        return _Result.ToActionResult();
    }

    // Publish: for a fixed-seed game, run the warm-up and pin CatalogueHash + BaselineDigest.
    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult<ScenarioFingerprintResponse>> Publish(Guid id, CancellationToken ct)
    {
        var _Result = await this.Sender.Send(new PublishSessionDefinitionInputPort(id), ct);

        return _Result.ToActionResult();
    }

    #endregion

    #region - - - Nested Types - - -

    // Shared body for create/update. Enums bind by name or number (SeedPolicy: Fixed | 1). Nullable
    // fields carry the policy-dependent values: FixedSeed for Fixed, TickBudget for TickBudget,
    // SimStartTime for a pinned sim epoch.
    public sealed record UpsertSessionDefinitionBody(
        string Name,
        string Description,
        SeedPolicy SeedPolicy,
        long? FixedSeed,
        double SimSpanPerTickSeconds,
        decimal StartingCash,
        int MaxTradesPerRun,
        TickRatePolicy TickRatePolicy,
        int TickRateMs,
        DurationPolicy DurationPolicy,
        int? TickBudget,
        DateTime? SimStartTime,
        IReadOnlyList<string>? UniverseSymbols,
        // News arrival ("OpenRandom" | "None"); interval only meaningful for OpenRandom,
        // null => the classic 120-tick cadence.
        NewsMode NewsMode,
        int? NewsSpawnIntervalTicks);

    #endregion
}
