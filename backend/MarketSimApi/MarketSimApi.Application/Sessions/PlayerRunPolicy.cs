namespace MarketSimApi.Application.Sessions;

// Player-layer knobs for one run: bankroll and trade cap (BUYS only — sells are exits and are
// never capped). Shared by portfolio registration and order enforcement; never fed into the
// market engine (they do not affect the baseline path).
public readonly record struct PlayerRunPolicy(decimal StartingCash, int MaxTradesPerRun);
