// Client mirror of the backend's SessionDefinitionRules (Application/Features/Sessions/
// Definitions). Kept in sync by hand: the server is authoritative and re-validates every write —
// these just let the builder form fail fast with native validity instead of a round-trip.
export const SESSION_POLICY_BOUNDS = {
    minTickRateMs: 25,
    maxTickRateMs: 2000,
    tickRateStepMs: 25,
    minUniverseSymbols: 2,
    maxUniverseSymbols: 12,
    maxNameLength: 128,
    maxDescriptionLength: 1024,
} as const;
