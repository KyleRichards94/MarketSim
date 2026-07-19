namespace MarketSimApi.Application.Features.Sessions.Start
{
    public sealed record StartSessionResponse(
        Guid SessionID,
        DateTime StartedAt,
        Guid? DefinitionID,
        string DefinitionName,
        int TickRateMs,
        bool TickRateLocked,
        int? TickBudget,
        decimal StartingCash,
        int MaxTradesPerRun,
        Guid? RejoinSessionId = null);
}
