namespace MarketSimApi.Application.Features.Sessions.Definitions;

// Shared validation bounds for authoring a game-type. The tick-rate bounds mirror the hub's
// runtime clamp (SessionHub.MinTickRateMs / MaxTickRateMs) so a definition can never be
// authored at a rate the hub would silently clamp at run time.
public static class SessionDefinitionRules
{
    public const int MinTickRateMs = 25;
    public const int MaxTickRateMs = 2000;
}
