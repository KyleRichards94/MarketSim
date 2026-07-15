namespace MarketSimApi.Application.Simulation.Portfolios;

// One user's LIVE portfolio inside a running session: cash, open positions, and banked P&L.
// This is the in-memory working copy of a SessionPortfolio row — fills mutate it on the hub's
// invocation threads, the broadcast loop marks it to market every frame, so every mutation and
// read happens under one small lock.
//
// DETERMINISM: the portfolio is a pure OBSERVER of the market. It holds no random stream and
// never feeds anything back into the engine, so registering (or not registering) a portfolio
// can never change the tick digest a seeded challenge stands on.
//
// Long-only for now: sells are clamped to the held quantity, buys to available cash. Shorts,
// margin, and stop-loss/take-profit triggers arrive with the order-placement feature.
public sealed class SessionPortfolioState
{
    #region - - - Fields - - -

    private readonly object m_StateLock = new();

    // Ordinal-sorted so position lists always render (and serialize) in the same order.
    private readonly SortedDictionary<string, OpenPosition> PositionsBySymbol = new(StringComparer.Ordinal);

    private decimal m_Cash;
    private decimal m_RealizedPnL;

    #endregion

    #region - - - Constructors - - -

    public SessionPortfolioState(Guid portfolioID, Guid userID, decimal startingCash, decimal cash, decimal realizedPnL)
    {
        this.PortfolioID = portfolioID;
        this.UserID = userID;
        this.StartingCash = startingCash;
        this.m_Cash = cash;
        this.m_RealizedPnL = realizedPnL;
    }

    #endregion

    #region - - - Properties - - -

    public Guid PortfolioID { get; }

    public Guid UserID { get; }

    public decimal StartingCash { get; }

    #endregion

    #region - - - Methods - - -

    // Value the account against the latest frame: cash plus every open position at its
    // instrument's last traded price. Instruments missing from the frame (never the case today
    // — every frame carries all 12) fall back to the position's average cost.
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

            return new PortfolioView(
                this.PortfolioID,
                tickIndex,
                latestTick.SimTime,
                this.StartingCash,
                this.m_Cash,
                this.m_Cash + _PositionsValue,
                this.m_RealizedPnL,
                _UnrealizedPnL,
                _Positions);
        }
    }

    // Book a fill into the account. Buys grow the position at a blended average cost; sells
    // shrink it and bank (price - average cost) x quantity as realized P&L. Returns false when
    // the fill would need more cash than is free or more shares than are held — the caller
    // (order placement, next feature) rejects the order before it ever reaches the book.
    public bool TryApplyFill(string symbol, OrderSide side, int quantity, decimal price)
    {
        if (quantity <= 0 || price <= 0m)
            return false;

        lock (this.m_StateLock)
        {
            if (side == OrderSide.Buy)
            {
                var _Cost = price * quantity;
                if (_Cost > this.m_Cash)
                    return false;

                if (!this.PositionsBySymbol.TryGetValue(symbol, out var _Position))
                    _Position = this.PositionsBySymbol[symbol] = new OpenPosition();

                _Position.AverageCost = (_Position.AverageCost * _Position.Quantity + _Cost) / (_Position.Quantity + quantity);
                _Position.Quantity += quantity;
                this.m_Cash -= _Cost;
                return true;
            }

            if (!this.PositionsBySymbol.TryGetValue(symbol, out var _HeldPosition) || _HeldPosition.Quantity < quantity)
                return false;

            this.m_RealizedPnL += (price - _HeldPosition.AverageCost) * quantity;
            this.m_Cash += price * quantity;
            _HeldPosition.Quantity -= quantity;
            if (_HeldPosition.Quantity == 0)
                this.PositionsBySymbol.Remove(symbol);

            return true;
        }
    }

    #endregion

    #region - - - Nested Types - - -

    private sealed class OpenPosition
    {
        public int Quantity { get; set; }

        public decimal AverageCost { get; set; }
    }

    #endregion
}
