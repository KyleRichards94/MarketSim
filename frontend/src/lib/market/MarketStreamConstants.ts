// Shared client mirrors of server stream policy (SessionHub). Kept in one place so the
// history cache, smear engine, and tick-rate UI stay aligned without hunting for duplicates.

/** Rolling trade tape capacity — history cache and smear buffer both retain this many prints. */
export const RECENT_TRADE_CAPACITY = 40;

/** Hub broadcast floor (SessionHub.MinBroadcastIntervalMs) — frames never arrive faster than this. */
export const MIN_BROADCAST_INTERVAL_MS = 100;
