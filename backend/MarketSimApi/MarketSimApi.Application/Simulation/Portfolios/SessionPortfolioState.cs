using MarketSimApi.Application.Sessions;

namespace MarketSimApi.Application.Simulation.Portfolios;

// One user's LIVE portfolio inside a running session: cash, open positions, and banked P&L.
// This is the in-memory working copy of a SessionPortfolio row — the sim loop settles fills
// into it as player orders trade, the broadcast loop marks it to market every frame, so every
// mutation and read happens under one small lock.
//
// RESERVATIONS: player orders live in the SAME book as bot orders, so an order can rest for
// many ticks before a bot trades into it. To guarantee every book fill can settle, placement
// escrows the worst case up front — a buy reserves cash at its limit price, a sell reserves
// the shares — and fills draw down the escrow (buys refund the difference when they fill
// cheaper than the reserve). Cancelling releases whatever escrow remains. Reserved cash and
// reserved shares are still the player's property: equity and position views include them.
//
// Long-only for now: sells are capped at unreserved held shares, buys at unreserved cash.
public sealed class SessionPortfolioState
{
    #region - - - Fields - - -

    private readonly object m_StateLock = new();

    // Ordinal-sorted so position lists always render (and serialize) in the same order.
    private readonly SortedDictionary<string, OpenPosition> PositionsBySymbol = new(StringComparer.Ordinal);

    // Free cash and escrowed cash. Their SUM is the account's real cash (what the DB row and
    // the stream report); the split only governs what new buys may spend.
    private decimal m_Cash;
    private decimal m_ReservedCash;
    private decimal m_RealizedPnL;

    // Completed BUY trades this run (terminal Filled/PartiallyFilled — the AGB-16 count rule;
    // sells are exits and never spend the budget). Seeded from the order log on first attach
    // so a server restart cannot reset the cap; incremented by the sim-side event pump.
    private int m_TradesUsed;

    #endregion

    #region - - - Constructors - - -

    public SessionPortfolioState(Guid portfolioID, Guid userID, PlayerRunPolicy policy, decimal cash, decimal realizedPnL, int tradesUsed = 0)
    {
        this.PortfolioID = portfolioID;
        this.UserID = userID;
        this.StartingCash = policy.StartingCash;
        this.MaxTradesPerRun = policy.MaxTradesPerRun;
        this.m_Cash = cash;
        this.m_RealizedPnL = realizedPnL;
        this.m_TradesUsed = tradesUsed;
    }

    #endregion

    #region - - - Properties - - -

    public Guid PortfolioID { get; }

    public Guid UserID { get; }

    public decimal StartingCash { get; }

    // The account's whole cash balance, escrow included — the number the SessionPortfolio row
    // persists. Locked reads: decimals are not atomic and the sim loop may be mid-fill.
    public decimal TotalCashBalance
    {
        get { lock (this.m_StateLock) return this.m_Cash + this.m_ReservedCash; }
    }

    public decimal RealizedPnL
    {
        get { lock (this.m_StateLock) return this.m_RealizedPnL; }
    }
    
    public int MaxTradesPerRun { get; }

    public int TradesUsed => Volatile.Read(ref this.m_TradesUsed);

    // False = the run's trade cap is spent and new BUYS must be rejected at placement (sells
    // always go through — a capped player can still exit). Working orders placed under the
    // cap still complete (their escrow already committed).
    public bool HasTradeCapacity => this.TradesUsed < this.MaxTradesPerRun;

    #endregion

    #region - - - Methods - - -

    // Shares of one symbol the account holds (escrowed sells included) / still free to commit
    // to a new sell order.
    public int HeldQuantity(string symbol)
    {
        lock (this.m_StateLock)
            return this.PositionsBySymbol.TryGetValue(symbol, out var _Position) ? _Position.Quantity : 0;
    }

    public int FreeQuantity(string symbol)
    {
        lock (this.m_StateLock)
            return this.PositionsBySymbol.TryGetValue(symbol, out var _Position)
                ? _Position.Quantity - _Position.ReservedQuantity
                : 0;
    }

    public void RecordCompletedTrade() => Interlocked.Increment(ref this.m_TradesUsed);

    // --- Placement escrow ---

    // Escrow the worst-case cost of a buy order (limit price x quantity). False = the free
    // cash cannot cover it and the order must be rejected before it reaches the book.
    public bool TryReserveCash(decimal amount)
    {
        lock (this.m_StateLock)
        {
            if (amount <= 0m || amount > this.m_Cash)
                return false;

            this.m_Cash -= amount;
            this.m_ReservedCash += amount;
            return true;
        }
    }

    public void ReleaseReservedCash(decimal amount)
    {
        lock (this.m_StateLock)
        {
            var _Released = Math.Min(amount, this.m_ReservedCash);
            this.m_ReservedCash -= _Released;
            this.m_Cash += _Released;
        }
    }

    // Escrow shares behind a sell order. False = the unreserved position cannot cover it.
    public bool TryReserveShares(string symbol, int quantity)
    {
        lock (this.m_StateLock)
        {
            if (quantity <= 0
                || !this.PositionsBySymbol.TryGetValue(symbol, out var _Position)
                || _Position.Quantity - _Position.ReservedQuantity < quantity)
                return false;

            _Position.ReservedQuantity += quantity;
            return true;
        }
    }

    public void ReleaseReservedShares(string symbol, int quantity)
    {
        lock (this.m_StateLock)
        {
            if (this.PositionsBySymbol.TryGetValue(symbol, out var _Position))
                _Position.ReservedQuantity = Math.Max(0, _Position.ReservedQuantity - quantity);
        }
    }

    // --- Fill settlement (the book already traded; escrow guarantees these cannot fail) ---

    // A buy fill: spend from escrow at the actual trade price, refund the escrow surplus
    // (fills at or below the reserved limit price), and grow the position at a blended
    // average cost.
    public void ApplyReservedBuyFill(string symbol, int quantity, decimal fillPrice, decimal reservedPrice)
    {
        lock (this.m_StateLock)
        {
            var _Cost = fillPrice * quantity;
            var _Escrowed = reservedPrice * quantity;

            this.m_ReservedCash -= Math.Min(_Escrowed, this.m_ReservedCash);
            this.m_Cash += _Escrowed - _Cost;

            if (!this.PositionsBySymbol.TryGetValue(symbol, out var _Position))
                _Position = this.PositionsBySymbol[symbol] = new OpenPosition();

            _Position.AverageCost = (_Position.AverageCost * _Position.Quantity + _Cost) / (_Position.Quantity + quantity);
            _Position.Quantity += quantity;
        }
    }

    // A sell fill: hand over escrowed shares, bank (price - average cost) x quantity as
    // realized P&L, and take the proceeds as free cash.
    public void ApplyReservedSellFill(string symbol, int quantity, decimal fillPrice)
    {
        lock (this.m_StateLock)
        {
            if (!this.PositionsBySymbol.TryGetValue(symbol, out var _Position))
                return;

            _Position.ReservedQuantity = Math.Max(0, _Position.ReservedQuantity - quantity);
            _Position.Quantity -= quantity;
            this.m_RealizedPnL += (fillPrice - _Position.AverageCost) * quantity;
            this.m_Cash += fillPrice * quantity;

            if (_Position.Quantity <= 0)
                this.PositionsBySymbol.Remove(symbol);
        }
    }

    // Value the account against the latest frame: all cash (escrow included) plus every open
    // position at its instrument's last traded price. Instruments missing from the frame
    // (never the case today — every frame carries all 12) fall back to average cost.
    public PortfolioView MarkToMarket(SessionTick latestTick, long tickIndex)
    {
        var _LastPriceBySymbol = new Dictionary<string, decimal>(latestTick.Instruments.Count, StringComparer.Ordinal);
        foreach (var _Instrument in latestTick.Instruments)
            _LastPriceBySymbol[_Instrument.Symbol] = _Instrument.LastPrice;

        lock (this.m_StateLock)
        {
            var _Positions = new List<PositionView>(this.PositionsBySymbol.Count);
            var _UnrealizedPnL = 0m;
            var _PositionsValue = 0m;

            foreach (var (_Symbol, _Position) in this.PositionsBySymbol)
            {
                var _MarkPrice = _LastPriceBySymbol.TryGetValue(_Symbol, out var _LastPrice) ? _LastPrice : _Position.AverageCost;
                var _PositionUnrealized = (_MarkPrice - _Position.AverageCost) * _Position.Quantity;

                _Positions.Add(new PositionView(_Symbol, _Position.Quantity, _Position.AverageCost, _MarkPrice, _PositionUnrealized));
                _UnrealizedPnL += _PositionUnrealized;
                _PositionsValue += _MarkPrice * _Position.Quantity;
            }

            var _TotalCash = this.m_Cash + this.m_ReservedCash;

            return new PortfolioView(
                this.PortfolioID,
                tickIndex,
                latestTick.SimTime,
                this.StartingCash,
                _TotalCash,
                _TotalCash + _PositionsValue,
                this.m_RealizedPnL,
                _UnrealizedPnL,
                this.TradesUsed,
                this.MaxTradesPerRun,
                _Positions);
        }
    }

    #endregion

    #region - - - Nested Types - - -

    private sealed class OpenPosition
    {
        public int Quantity { get; set; }

        public int ReservedQuantity { get; set; }

        public decimal AverageCost { get; set; }
    }

    #endregion
}
