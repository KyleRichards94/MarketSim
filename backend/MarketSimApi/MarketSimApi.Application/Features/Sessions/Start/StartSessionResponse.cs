namespace MarketSimApi.Application.Features.Sessions.Start
{
    public sealed record StartSessionResponse(
        Guid SessionID,
        DateTime StartedAt,
        Guid? DefinitionID,
        string DefinitionName,
        int SpeedLevel,
        bool SpeedLocked,
        int? TickBudget);
}
