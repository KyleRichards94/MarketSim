![[Pasted image 20260718155638.png|697]]The refresh tokens dont seem to be being correctly handled. 



Opening multiple sessions for a single logged in user in multiple windows causes game tickes to leak into seperate sessions. 


---

**2026-07-19 · Ended sessions are replayable with carried-over cash** (found testing the lobby).
`TradingSession` has no terminal state — "SessionEnded" is only a wire event, and Join checks
row existence only. Rejoining a budget-spent session rebuilds the identical seeded market at
tick 0 while the `SessionPortfolio` row keeps the last run's ending cash/P&L: replay with
foreknowledge, funded by the previous attempt. **Resolution owned by the session-finalization
step of the scoring flow** — see [[Scoring Policy & Leaderboards]] §7 (Session finalization):
persist an ended marker, finalize portfolios into scored runs, reject joins to ended sessions.
→ **RESOLVED 2026-07-19** on branch `19-07-2026-scoring-finalization`: `EndedAt` persists at
the budget boundary, joins to ended sessions return 409, and finalized portfolios become
`ChallengeRun` scores ([[Scoring Policy & Leaderboards]] §7 implemented).
