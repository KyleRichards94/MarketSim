namespace MarketSimApi.Application.Simulation;

// A price-time priority limit order book for a single instrument. An incoming order is
// matched against the best prices on the opposite side; any unfilled remainder rests as
// passive liquidity. ONE shared liquidity pool: bots and players submit through the same
// method and rest in the same levels — a player order consumes depth, sits in the queue, and
// moves price exactly like any bot order. Deliberately in-memory and single-threaded — one
// book per session loop, so no locking is needed here.
public sealed class OrderBook
{
    #region - - - Fields - - -

    // Bids are keyed highest-price-first, asks lowest-price-first, so Keys.First() is always
    // the best price on each side. Each price level is a FIFO queue, giving earlier orders at
    // the same price fill priority (the "time" in price-time priority).
    private readonly SortedDictionary<decimal, Queue<Order>> Bids
        = new(Comparer<decimal>.Create((a, b) => b.CompareTo(a)));

    private readonly SortedDictionary<decimal, Queue<Order>> Asks = new();

    #endregion

    #region - - - Properties - - -

    public decimal? BestBid => this.Bids.Count > 0 ? this.Bids.Keys.First() : null;

    public decimal? BestAsk => this.Asks.Count > 0 ? this.Asks.Keys.First() : null;

    #endregion

    #region - - - Methods - - -

    // Submit an order, matching it against resting liquidity on the opposite side. Returns
    // the trades produced (may be empty); the unfilled remainder, if any, joins the book.
    // executedAt is SIMULATED time supplied by the caller — the book never reads a wall clock,
    // so a seeded run stamps identical times on every machine.
    public IReadOnlyList<Trade> Submit(Order order, DateTime executedAt)
    {
        var _Trades = new List<Trade>();
        var _Opposite = order.Side == OrderSide.Buy ? this.Asks : this.Bids;

        while (order.Remaining > 0 && _Opposite.Count > 0)
        {
            var _BestPrice = _Opposite.Keys.First();
            if (!Crosses(order, _BestPrice))
                break;

            var _Level = _Opposite[_BestPrice];
            var _Maker = _Level.Peek();
            var _Fill = Math.Min(order.Remaining, _Maker.Remaining);

            order.Remaining -= _Fill;
            _Maker.Remaining -= _Fill;
            _Trades.Add(new Trade(_BestPrice, _Fill, order.Side, _Maker.Id, order.Id, executedAt));

            if (_Maker.Remaining == 0)
                _Level.Dequeue();
            if (_Level.Count == 0)
                _Opposite.Remove(_BestPrice);
        }

        if (order.Remaining > 0)
            this.Rest(order);

        return _Trades;
    }

    // Pull a resting order out of the book (players can cancel; bots never do). Rebuilds the
    // order's price level without it — levels are a handful of orders, so the rebuild is
    // cheaper than complicating the matching loop with tombstones.
    public bool TryCancel(long orderId)
        => CancelFromSide(this.Bids, orderId) || CancelFromSide(this.Asks, orderId);

    private static bool CancelFromSide(SortedDictionary<decimal, Queue<Order>> side, long orderId)
    {
        foreach (var (_Price, _Level) in side)
        {
            if (!_Level.Any(restingOrder => restingOrder.Id == orderId))
                continue;

            var _Survivors = _Level.Where(restingOrder => restingOrder.Id != orderId).ToList();
            _Level.Clear();
            foreach (var _Survivor in _Survivors)
                _Level.Enqueue(_Survivor);

            if (_Level.Count == 0)
                side.Remove(_Price);

            return true;
        }

        return false;
    }

    // The aggregated top of each side, deepest priced levels dropped, for a client snapshot.
    public IReadOnlyList<PriceLevelView> TopBids(int depth) => Aggregate(this.Bids, depth);

    public IReadOnlyList<PriceLevelView> TopAsks(int depth) => Aggregate(this.Asks, depth);

    private static bool Crosses(Order order, decimal restingPrice)
        => order.Side == OrderSide.Buy ? order.Price >= restingPrice : order.Price <= restingPrice;

    private void Rest(Order order)
    {
        var _Side = order.Side == OrderSide.Buy ? this.Bids : this.Asks;
        if (!_Side.TryGetValue(order.Price, out var _Level))
        {
            _Level = new Queue<Order>();
            _Side[order.Price] = _Level;
        }

        _Level.Enqueue(order);
    }

    private static IReadOnlyList<PriceLevelView> Aggregate(SortedDictionary<decimal, Queue<Order>> side, int depth)
    {
        var _Levels = new List<PriceLevelView>(depth);
        foreach (var _Pair in side)
        {
            if (_Levels.Count == depth)
                break;

            _Levels.Add(new PriceLevelView(_Pair.Key, _Pair.Value.Sum(o => o.Remaining)));
        }

        return _Levels;
    }

    #endregion
}
