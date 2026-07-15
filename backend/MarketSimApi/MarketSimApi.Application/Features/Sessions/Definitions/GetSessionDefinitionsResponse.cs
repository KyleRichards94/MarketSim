namespace MarketSimApi.Application.Features.Sessions.Definitions
{
    public sealed record GetSessionDefinitionsResponse(IReadOnlyList<SessionDefinitionBody> definitions);

    public sealed record SessionDefinitionBody(
        Guid id,
        string name,
        string description,
        string seedPolicy,
        string tickRatePolicy,
        int tickRateMs,
        double simSpanPerTickSeconds,
        string durationPolicy,
        int? tickBudget,
        string? baselineDigest);
}
