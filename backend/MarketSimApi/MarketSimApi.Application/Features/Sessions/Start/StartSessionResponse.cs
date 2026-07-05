namespace MarketSimApi.Application.Features.Sessions.Start
{
    public sealed record StartSessionResponse(Guid SessionID, DateTime StartedAt);
}
