namespace MarketSimApi.Application.Simulation.Portfolios;

// Session-account defaults. Everyone opens with the same flat bankroll so seeded-challenge
// leaderboards compare like with like; making this a per-SessionDefinition knob (different
// game-types, different bankrolls) is the natural next step.
public static class PortfolioDefaults
{
    public const decimal StartingCash = 100_000m;
}
