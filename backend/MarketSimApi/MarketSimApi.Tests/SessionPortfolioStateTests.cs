using MarketSimApi.Application.Sessions;
using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Portfolios;
using Xunit;

namespace MarketSimApi.Tests;

// The account arithmetic order placement stands on. Because player orders live in the shared
// book and can rest for many ticks, placement ESCROWS the worst case (cash at the limit price
// for buys, the shares for sells) and fills settle against that escrow — these tests pin the
// escrow/settle arithmetic: blended average cost, escrow refunds on price improvement,
// realized P&L on sells, and the reserve guards.
public class SessionPortfolioStateTests
{
    #region - - - Methods - - -

    [Fact]
    public void BuyFills_BlendAverageCost_AndRefundEscrowSurplus()
    {
        var _Portfolio = NewPortfolio(startingCash: 10_000m);

        // Escrowed at a worst-case 110, filled at 100 — the 10/share surplus refunds to cash.
        Assert.True(_Portfolio.TryReserveCash(10 * 110m));
        _Portfolio.ApplyReservedBuyFill("NOVA", quantity: 10, fillPrice: 100m, reservedPrice: 110m);

        Assert.True(_Portfolio.TryReserveCash(10 * 200m));
        _Portfolio.ApplyReservedBuyFill("NOVA", quantity: 10, fillPrice: 200m, reservedPrice: 200m);

        var _View = _Portfolio.MarkToMarket(FrameWithPrice("NOVA", 150m), tickIndex: 1);

        var _Position = Assert.Single(_View.Positions);
        Assert.Equal(20, _Position.Quantity);
        Assert.Equal(150m, _Position.AverageCost);
        Assert.Equal(7_000m, _View.Cash);           // 10,000 - 1,000 - 2,000; the escrow surplus came back
        Assert.Equal(10_000m, _View.Equity);        // cash 7,000 + 20 x 150
        Assert.Equal(0m, _View.UnrealizedPnL);      // marked exactly at blended cost
    }

    [Fact]
    public void SellFills_BankRealizedPnL_AndCloseOutPositions()
    {
        var _Portfolio = NewPortfolio(startingCash: 10_000m);
        Assert.True(_Portfolio.TryReserveCash(10 * 100m));
        _Portfolio.ApplyReservedBuyFill("NOVA", quantity: 10, fillPrice: 100m, reservedPrice: 100m);

        Assert.True(_Portfolio.TryReserveShares("NOVA", 10));
        _Portfolio.ApplyReservedSellFill("NOVA", quantity: 10, fillPrice: 130m);

        var _View = _Portfolio.MarkToMarket(FrameWithPrice("NOVA", 130m), tickIndex: 2);

        Assert.Empty(_View.Positions);
        Assert.Equal(300m, _View.RealizedPnL);      // 10 x (130 - 100)
        Assert.Equal(10_300m, _View.Cash);
        Assert.Equal(10_300m, _View.Equity);
        Assert.Equal(0, _Portfolio.HeldQuantity("NOVA"));
    }

    [Fact]
    public void ReserveGuards_RejectOverspends_AndOversells()
    {
        var _Portfolio = NewPortfolio(startingCash: 1_000m);

        Assert.False(_Portfolio.TryReserveCash(1_100m));            // more than free cash
        Assert.False(_Portfolio.TryReserveShares("NOVA", 1));       // holds none

        Assert.True(_Portfolio.TryReserveCash(1_000m));
        _Portfolio.ApplyReservedBuyFill("NOVA", quantity: 10, fillPrice: 100m, reservedPrice: 100m);

        Assert.True(_Portfolio.TryReserveShares("NOVA", 6));        // 6 of 10 escrowed to a sell
        Assert.False(_Portfolio.TryReserveShares("NOVA", 5));       // only 4 remain free
        Assert.Equal(4, _Portfolio.FreeQuantity("NOVA"));
        Assert.Equal(10, _Portfolio.HeldQuantity("NOVA"));

        _Portfolio.ReleaseReservedShares("NOVA", 6);                // cancel path: escrow returns
        Assert.Equal(10, _Portfolio.FreeQuantity("NOVA"));
    }

    [Fact]
    public void EscrowedCash_StillCountsAsCash_InTheMarkedView()
    {
        var _Portfolio = NewPortfolio(startingCash: 10_000m);

        Assert.True(_Portfolio.TryReserveCash(4_000m));             // a resting buy's escrow

        var _View = _Portfolio.MarkToMarket(FrameWithPrice("NOVA", 100m), tickIndex: 3);
        Assert.Equal(10_000m, _View.Cash);                          // escrow is still the player's money
        Assert.Equal(10_000m, _View.Equity);
        Assert.Equal(10_000m, _Portfolio.TotalCashBalance);

        _Portfolio.ReleaseReservedCash(4_000m);                     // cancel path: nothing lost
        Assert.True(_Portfolio.TryReserveCash(10_000m));
    }

    [Fact]
    public void MarkToMarket_ValuesEveryPositionAtItsLastPrice()
    {
        var _Portfolio = NewPortfolio(startingCash: 10_000m);
        Assert.True(_Portfolio.TryReserveCash(10 * 100m));
        _Portfolio.ApplyReservedBuyFill("NOVA", quantity: 10, fillPrice: 100m, reservedPrice: 100m);
        Assert.True(_Portfolio.TryReserveCash(5 * 200m));
        _Portfolio.ApplyReservedBuyFill("BYTE", quantity: 5, fillPrice: 200m, reservedPrice: 200m);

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

    [Fact]
    public void TradeCap_CountsCompletedTrades_AndSpendsCapacity()
    {
        // Seeded at 1 completed trade (a restart re-reading the order log) with a cap of 3.
        var _Portfolio = new SessionPortfolioState(
            Guid.NewGuid(), Guid.NewGuid(), new PlayerRunPolicy(10_000m, MaxTradesPerRun: 3), 10_000m, realizedPnL: 0m, tradesUsed: 1);

        Assert.True(_Portfolio.HasTradeCapacity);

        _Portfolio.RecordCompletedTrade();
        _Portfolio.RecordCompletedTrade();

        Assert.Equal(3, _Portfolio.TradesUsed);
        Assert.False(_Portfolio.HasTradeCapacity);

        // The stream view carries the budget so the trade ticket can render n / max.
        var _View = _Portfolio.MarkToMarket(FrameWithPrice("NOVA", 100m), tickIndex: 1);
        Assert.Equal(3, _View.TradesUsed);
        Assert.Equal(3, _View.MaxTradesPerRun);
    }

    private static SessionPortfolioState NewPortfolio(decimal startingCash)
        => new(Guid.NewGuid(), Guid.NewGuid(), new PlayerRunPolicy(startingCash, 10_000), startingCash, realizedPnL: 0m);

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
