using System.Security.Cryptography;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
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

            SpeedLevel = _Definition?.SpeedLevel ?? 0,
            SpeedLocked = _Definition?.SpeedPolicy == SpeedPolicy.Locked,
            TickBudget = _Definition?.DurationPolicy == DurationPolicy.TickBudget ? _Definition.TickBudget : null,

            // Seeded runs start the sim clock at the definition's fixed epoch so timestamps (and
            // therefore the tick digest) reproduce; free play just starts "now".
            SimStartTime = _Definition?.SimStartTime ?? _StartedAt,
        };

        await this.Sessions.CreateAsync(_Session, cancellationToken);

        return new StartSessionResponse(
            _Session.ID,
            _Session.StartedAt,
            _Session.DefinitionID,
            _Definition?.Name ?? "Free Play (ad-hoc)",
            _Session.SpeedLevel,
            _Session.SpeedLocked,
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
