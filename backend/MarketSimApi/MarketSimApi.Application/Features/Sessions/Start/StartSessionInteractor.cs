using System.Security.Cryptography;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Application.Simulation;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Start;

// Starts one RUN of a game-type: loads the SessionDefinition, resolves its policies (draws or
// copies the seed, fixes the speed level, copies the tick budget), and snapshots everything onto
// the TradingSession row so the run is self-describing even if the definition is edited later.
public sealed class StartSessionInteractor(
    ISessionRepository sessions,
    ISessionDefinitionRepository sessionDefinitions,
    IDateTime dateTime) : IRequestHandler<StartSessionInputPort, Result<StartSessionResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionRepository Sessions = sessions;
    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;
    private readonly IDateTime DateTime = dateTime;

    private static readonly Error DefinitionNotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<StartSessionResponse>> Handle(StartSessionInputPort request, CancellationToken cancellationToken)
    {
        SessionDefinition? _Definition = null;
        if (request.DefinitionID.HasValue)
        {
            _Definition = await this.SessionDefinitions.GetAsync(request.DefinitionID.Value, cancellationToken);
            if (_Definition is null)
                return Result<StartSessionResponse>.Failure(DefinitionNotFound);
        }

        var _StartedAt = this.DateTime.UtcNow();

        var _Session = new TradingSession
        {
            ID = Guid.NewGuid(),
            StartedAt = _StartedAt,
            DefinitionID = _Definition?.ID,

            // Fixed seed => every run of this definition faces the identical baseline market.
            // RandomPerRun (or no definition) => draw once now; recording it keeps even free
            // play reproducible after the fact.
            Seed = _Definition is { SeedPolicy: SeedPolicy.Fixed, FixedSeed: not null }
                ? _Definition.FixedSeed.Value
                : DrawRandomSeed(),

            // The time model: the horizon (sim span per tick) is the definition's design choice;
            // the pacing (tick rate) is either locked or just the opening value the user may move.
            // Ad-hoc free play takes the GamePace recipe (a day per tick, a year per real minute).
            SimSpanPerTickSeconds = _Definition?.SimSpanPerTickSeconds is > 0 ? _Definition.SimSpanPerTickSeconds : GamePace.SimSpanPerTickSeconds,
            TickRateMs = _Definition?.TickRateMs is > 0 ? _Definition.TickRateMs : GamePace.DefaultTickRateMs,
            TickRateLocked = _Definition?.TickRatePolicy == TickRatePolicy.Locked,
            TickBudget = _Definition?.DurationPolicy == DurationPolicy.TickBudget ? _Definition.TickBudget : null,

            // Seeded runs start the sim clock at the definition's fixed epoch so timestamps (and
            // therefore the tick digest) reproduce; free play just starts "now".
            SimStartTime = _Definition?.SimStartTime ?? _StartedAt,

            // Snapshot the definition's asset pool so the run's universe is fixed even if the
            // definition is edited later. Null => the engine runs the full static grid.
            UniverseSymbolsJson = _Definition?.UniverseSymbolsJson,

            // Snapshot the news policy the same way (no definition => the classic tape).
            NewsMode = _Definition?.NewsMode ?? NewsMode.OpenRandom,
            NewsSpawnIntervalTicks = _Definition?.NewsSpawnIntervalTicks,
        };

        await this.Sessions.CreateAsync(_Session, cancellationToken);

        return new StartSessionResponse(
            _Session.ID,
            _Session.StartedAt,
            _Session.DefinitionID,
            _Definition?.Name ?? "Free Play (ad-hoc)",
            _Session.TickRateMs,
            _Session.TickRateLocked,
            _Session.TickBudget);
    }

    // Free-play seeds only need uniqueness, not a pinned algorithm — the seed is RESOLVED here
    // and stored; determinism starts from the stored value.
    private static long DrawRandomSeed()
    {
        Span<byte> _SeedBytes = stackalloc byte[8];
        RandomNumberGenerator.Fill(_SeedBytes);
        return BitConverter.ToInt64(_SeedBytes);
    }

    #endregion
}
