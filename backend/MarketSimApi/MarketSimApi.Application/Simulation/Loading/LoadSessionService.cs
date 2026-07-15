using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation.Loading
{
    // Fast-tracks a freshly built market through its pre-game history BEFORE the session is
    // served: WarmupTickCount ticks stepped as fast as the CPU allows, reduced to the compact
    // SessionWarmupView, and fingerprinted with the same TickDigest chain the golden-master
    // tests pin. The market path is a pure function of (seed, span, tick index), so the warm-up
    // is deterministic — market open simply becomes tick WarmupTickCount + 1 of the one timeline.
    //
    // Progress is reported in named stages so clients can animate a loading bar. The small pacing
    // delay between stage beats is WALL time only — it lets the bar breathe on screen and can
    // never touch the engine or the digest.
    public sealed class LoadSessionService
    {
        #region - - - Fields - - -

        public const int WarmupTickCount = 500;

        private const int StagePacingMs = 150;

        // The loading bar's stage callouts: each stage runs the warm-up up to its fraction of
        // WarmupTickCount, then reports. Flavour over fact — the real work is just Step() x500.
        private static readonly (double UpToFraction, string Stage)[] s_Stages =
        [
            (0.00, "Unlocking the exchange floor…"),
            (0.15, "Seeding a dozen order books…"),
            (0.30, "Waking the bot trading desks…"),
            (0.50, "Printing the overnight tape…"),
            (0.65, "Rolling the news calendar…"),
            (0.80, "Correlating the sectors…"),
            (1.00, "Ringing the opening bell…"),
        ];

        #endregion

        #region - - - Methods - - -

        // Run the warm-up on a market that has NOT yet been stepped. Reports each stage through
        // reportProgressAsync (the hub fans these out to the session group).
        public async Task<SessionWarmupView> LoadAsync(
            SessionMarket market,
            double simSpanPerTickSeconds,
            Func<SessionLoadProgressView, Task> reportProgressAsync,
            CancellationToken cancellationToken)
        {
            var _SimStartTime = market.Snapshot().SimTime;
            var _Digest = new TickDigest();
            var _SeriesBuilders = new List<InstrumentWarmupBuilder>();

            var _TicksCompleted = 0;
            var _SimOpenTime = _SimStartTime;
            foreach (var (_UpToFraction, _Stage) in s_Stages)
            {
                var _StageTargetTicks = (int)Math.Round(WarmupTickCount * _UpToFraction);
                while (_TicksCompleted < _StageTargetTicks)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var _Tick = market.Step();
                    _TicksCompleted++;
                    _SimOpenTime = _Tick.SimTime;
                    _Digest.Append(_Tick);

                    // Instrument order is fixed by the universe, so builders align by index.
                    if (_SeriesBuilders.Count == 0)
                        foreach (var _Instrument in _Tick.Instruments)
                            _SeriesBuilders.Add(new InstrumentWarmupBuilder(_Instrument.Symbol, _Instrument.Sector));

                    for (var _InstrumentIndex = 0; _InstrumentIndex < _Tick.Instruments.Count; _InstrumentIndex++)
                        _SeriesBuilders[_InstrumentIndex].AppendTick(_Tick.Instruments[_InstrumentIndex]);
                }

                await reportProgressAsync(new SessionLoadProgressView(
                    (int)Math.Round(_UpToFraction * 100),
                    _Stage,
                    _TicksCompleted,
                    WarmupTickCount));
                await Task.Delay(StagePacingMs, cancellationToken);
            }

            return new SessionWarmupView(
                _SimStartTime,
                _SimOpenTime,
                simSpanPerTickSeconds,
                WarmupTickCount,
                _Digest.Value,
                _SeriesBuilders.Select(builder => builder.Build()).ToList());
        }

        #endregion

        #region - - - Nested Types - - -

        // Accumulates one instrument's per-tick samples. High/low mine the tick's trade prints
        // (falling back to the close on a quiet tick) so pre-game candles keep real travel.
        private sealed class InstrumentWarmupBuilder(string symbol, string sector)
        {
            #region - - - Fields - - -

            private readonly string Symbol = symbol;
            private readonly string Sector = sector;
            private readonly List<decimal> Closes = new(WarmupTickCount);
            private readonly List<decimal> Highs = new(WarmupTickCount);
            private readonly List<decimal> Lows = new(WarmupTickCount);
            private readonly List<int> Volumes = new(WarmupTickCount);

            #endregion

            #region - - - Methods - - -

            public void AppendTick(MarketTick instrumentTick)
            {
                var _High = instrumentTick.LastPrice;
                var _Low = instrumentTick.LastPrice;
                var _Volume = 0;
                foreach (var _Trade in instrumentTick.Trades)
                {
                    _High = Math.Max(_High, _Trade.Price);
                    _Low = Math.Min(_Low, _Trade.Price);
                    _Volume += _Trade.Quantity;
                }

                this.Closes.Add(instrumentTick.LastPrice);
                this.Highs.Add(_High);
                this.Lows.Add(_Low);
                this.Volumes.Add(_Volume);
            }

            public InstrumentWarmupView Build()
                => new(this.Symbol, this.Sector, this.Closes, this.Highs, this.Lows, this.Volumes);

            #endregion
        }

        #endregion
    }
}
