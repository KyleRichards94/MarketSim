using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Portfolios;
using Xunit;

namespace MarketSimApi.Tests;

// The account arithmetic the coming order-placement feature will stand on: blended average
// cost on buys, realized P&L on sells, cash/holding guards, and mark-to-market valuation.
public class SessionPortfolioStateTests
{
    #region - - - Methods - - -

    [Fact]
    public void Buys_BlendAverageCost_And_SpendCash()
    {
        var _Portfolio = NewPortfolio(startingCash: 10_000m);

        Assert.True(_Portfolio.TryApplyFill("NOVA", OrderSide.Buy, quantity: 10, price: 100m));
        Assert.True(_Portfolio.TryApplyFill("NOVA", OrderSide.Buy, quantity: 10, price: 200m));

        var _View = _Portfolio.MarkToMarket(FrameWithPrice("NOVA", 150m), tickIndex: 1);

        var _Position = Assert.Single(_View.Positions);
        Assert.Equal(20, _Position.Quantity);
        Assert.Equal(150m, _Position.AverageCost);
        Assert.Equal(7_000m, _View.Cash);           // 10,000 - 1,000 - 2,000
        Assert.Equal(10_000m, _View.Equity);        // cash 7,000 + 20 x 150
        Assert.Equal(0m, _View.UnrealizedPnL);      // marked exactly at blended cost
    }

    [Fact]
    public void Sells_BankRealizedPnL_And_CloseOutPositions()
    {
        var _Portfolio = NewPortfolio(startingCash: 10_000m);
        _Portfolio.TryApplyFill("NOVA", OrderSide.Buy, quantity: 10, price: 100m);

        Assert.True(_Portfolio.TryApplyFill("NOVA", OrderSide.Sell, quantity: 10, price: 130m));

        var _View = _Portfolio.MarkToMarket(FrameWithPrice("NOVA", 130m), tickIndex: 2);

        Assert.Empty(_View.Positions);
        Assert.Equal(300m, _View.RealizedPnL);      // 10 x (130 - 100)
        Assert.Equal(10_300m, _View.Cash);
        Assert.Equal(10_300m, _View.Equity);
    }

    [Fact]
    public void Guards_RejectOverspends_And_Oversells()
    {
        var _Portfolio = NewPortfolio(startingCash: 1_000m);

        Assert.False(_Portfolio.TryApplyFill("NOVA", OrderSide.Buy, quantity: 11, price: 100m));  // needs 1,100
        Assert.False(_Portfolio.TryApplyFill("NOVA", OrderSide.Sell, quantity: 1, price: 100m));  // holds none

        var _View = _Portfolio.MarkToMarket(FrameWithPrice("NOVA", 100m), tickIndex: 3);
        Assert.Equal(1_000m, _View.Cash);
        Assert.Empty(_View.Positions);
    }

    [Fact]
    public void MarkToMarket_ValuesEveryPositionAtItsLastPrice()
    {
        var _Portfolio = NewPortfolio(startingCash: 10_000m);
        _Portfolio.TryApplyFill("NOVA", OrderSide.Buy, quantity: 10, price: 100m);
        _Portfolio.TryApplyFill("BYTE", OrderSide.Buy, quantity: 5, price: 200m);

        var _Frame = new SessionTick(DateTime.UnixEpoch, new List<MarketTick>
        {
            InstrumentAt("NOVA", 110m),
            InstrumentAt("BYTE", 180m),
        });

        var _View = _Portfolio.MarkToMarket(_Frame, tickIndex: 4);

        Assert.Equal(8_000m, _View.Cash);
        Assert.Equal(8_000m + 10 * 110m + 5 * 180m, _View.Equity);
        Assert.Equal(10 * 10m + 5 * -20m, _View.UnrealizedPnL);
        Assert.Equal(4, _View.TickIndex);
    }

    private static SessionPortfolioState NewPortfolio(decimal startingCash)
        => new(Guid.NewGuid(), Guid.NewGuid(), startingCash, startingCash, realizedPnL: 0m);

    private static SessionTick FrameWithPrice(string symbol, decimal lastPrice)
        => new(DateTime.UnixEpoch, new List<MarketTick> { InstrumentAt(symbol, lastPrice) });

    private static MarketTick InstrumentAt(string symbol, decimal lastPrice)
        => new(
            symbol,
            "Tech",
            lastPrice,
            Array.Empty<OrderView>(),
            Array.Empty<TradeView>(),
            Array.Empty<PriceLevelView>(),
            Array.Empty<PriceLevelView>(),
            ActiveShock: null);

    #endregion
}
