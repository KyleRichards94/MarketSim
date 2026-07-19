using MarketSimApi.Application.Sessions;
using MarketSimApi.Application.Simulation;
using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Application.Simulation.Portfolios;
using MarketSimApi.Application.Simulation.Trading;
using MarketSimApi.Domain.Entities;
using Xunit;

namespace MarketSimApi.Tests;

// Player orders through the REAL market: queued on the hub side, executed inside Step() in
// the same books the bots trade, settled against the portfolio escrow. These tests drive a
// seeded SessionMarket end to end — placement, fills, rejections, cancels, and the stop-loss/
// take-profit trigger watch.
public class PlayerOrderFlowTests
{
    #region - - - Fields - - -

    private const string Symbol = "NOVA";
    private const decimal StartingCash = 100_000m;

    #endregion

    #region - - - Methods - - -

    [Fact]
    public void MarketBuy_FillsInTheSharedBook_AndSettlesTheAccount()
    {
        var _Market = NewMarket();
        var _Portfolio = NewPortfolio();

        var _Ticket = PlaceOrder(_Market, _Portfolio, PlayerOrderSide.Buy, PlayerOrderType.Market, quantity: 10);
        var _Tick = _Market.Step();
        var _Events = _Market.DrainPlayerOrderEvents();

        var _FinalView = _Events[^1].View;
        Assert.Equal("Filled", _FinalView.Status);
        Assert.Equal(10, _FinalView.FilledQuantity);
        Assert.NotNull(_FinalView.AverageFillPrice);

        // The account settled at the fill prices: shares arrived, cash left, escrow cleared.
        Assert.Equal(10, _Portfolio.HeldQuantity(Symbol));
        Assert.Equal(StartingCash - _FinalView.AverageFillPrice!.Value * 10, _Portfolio.TotalCashBalance);

        // The order is REAL market activity: it printed on the instrument's shared tape.
        var _Instrument = _Tick.Instruments.Single(instrument => instrument.Symbol == Symbol);
        Assert.Contains(_Instrument.NewOrders, order => order.BotId == "player");
        Assert.NotEmpty(_Instrument.Trades);
        Assert.Equal(_Ticket.ID, _Events[^1].Ticket.ID);
    }

    [Fact]
    public void MarketBuy_BeyondFreeCash_IsRejected()
    {
        var _Market = NewMarket();
        var _Portfolio = new SessionPortfolioState(Guid.NewGuid(), Guid.NewGuid(), new PlayerRunPolicy(5m, 10_000), 5m, realizedPnL: 0m);

        PlaceOrder(_Market, _Portfolio, PlayerOrderSide.Buy, PlayerOrderType.Market, quantity: 10);
        _Market.Step();
        var _Events = _Market.DrainPlayerOrderEvents();

        var _View = Assert.Single(_Events).View;
        Assert.Equal("Rejected", _View.Status);
        Assert.Equal(0, _View.FilledQuantity);
        Assert.Equal(5m, _Portfolio.TotalCashBalance);
        Assert.Equal(0, _Portfolio.HeldQuantity(Symbol));
    }

    [Fact]
    public void Sell_WithoutAPosition_IsRejected()
    {
        var _Market = NewMarket();
        var _Portfolio = NewPortfolio();

        PlaceOrder(_Market, _Portfolio, PlayerOrderSide.Sell, PlayerOrderType.Market, quantity: 10);
        _Market.Step();
        var _Events = _Market.DrainPlayerOrderEvents();

        Assert.Equal("Rejected", Assert.Single(_Events).View.Status);
        Assert.Equal(StartingCash, _Portfolio.TotalCashBalance);
    }

    [Fact]
    public void RestingLimitBuy_Works_AndCancelReleasesItsEscrow()
    {
        var _Market = NewMarket();
        var _Portfolio = NewPortfolio();

        // A limit far below the market clamps to the tick's band floor — still below every
        // seeded ask, so it rests as passive depth instead of filling.
        var _Ticket = PlaceOrder(_Market, _Portfolio, PlayerOrderSide.Buy, PlayerOrderType.Limit, quantity: 10, limitPrice: 0.01m);
        _Market.Step();
        var _PlacementEvents = _Market.DrainPlayerOrderEvents();

        Assert.Equal("Working", _PlacementEvents[^1].View.Status);
        Assert.Equal(StartingCash, _Portfolio.TotalCashBalance);    // escrowed, not spent

        _Market.CancelPlayerOrder(_Ticket.ID, _Ticket.UserID);
        _Market.Step();
        var _CancelEvents = _Market.DrainPlayerOrderEvents();

        Assert.Contains(_CancelEvents, cancelEvent =>
            cancelEvent.Ticket.ID == _Ticket.ID && cancelEvent.View.Status == "Cancelled");
        Assert.Equal(StartingCash, _Portfolio.TotalCashBalance);    // escrow fully released
        Assert.True(_Portfolio.TryReserveCash(StartingCash));       // every cent is free again
    }

    [Fact]
    public void StopLoss_Arms_ThenFires_ThroughTheSameBook()
    {
        var _Market = NewMarket();
        var _Portfolio = NewPortfolio();

        PlaceOrder(_Market, _Portfolio, PlayerOrderSide.Buy, PlayerOrderType.Market, quantity: 10);
        _Market.Step();
        _Market.DrainPlayerOrderEvents();
        Assert.Equal(10, _Portfolio.HeldQuantity(Symbol));

        // A trigger at an absurdly high price means "last <= trigger" already holds, so the
        // stop arms and fires within the same tick — selling through the shared book.
        var _StopTicket = PlaceOrder(
            _Market, _Portfolio, PlayerOrderSide.Sell, PlayerOrderType.StopLoss, quantity: 10, triggerPrice: 1_000_000m);
        _Market.Step();
        var _Events = _Market.DrainPlayerOrderEvents();

        var _FinalView = _Events.Last(triggerEvent => triggerEvent.Ticket.ID == _StopTicket.ID).View;
        Assert.Equal("Filled", _FinalView.Status);
        Assert.Equal(10, _FinalView.FilledQuantity);
        Assert.Equal(0, _Portfolio.HeldQuantity(Symbol));
    }

    [Fact]
    public void StopLoss_Firing_Cancels_SiblingTakeProfit()
    {
        var _Market = NewMarket();
        var _Portfolio = NewPortfolio();

        PlaceOrder(_Market, _Portfolio, PlayerOrderSide.Buy, PlayerOrderType.Market, quantity: 10);
        _Market.Step();
        _Market.DrainPlayerOrderEvents();
        Assert.Equal(10, _Portfolio.HeldQuantity(Symbol));

        var _TakeProfitTicket = PlaceOrder(
            _Market, _Portfolio, PlayerOrderSide.Sell, PlayerOrderType.TakeProfit, quantity: 10, triggerPrice: 1_000_000m);
        var _StopTicket = PlaceOrder(
            _Market, _Portfolio, PlayerOrderSide.Sell, PlayerOrderType.StopLoss, quantity: 10, triggerPrice: 1_000_000m);
        _Market.Step();
        var _Events = _Market.DrainPlayerOrderEvents();

        Assert.Equal("Filled", _Events.Last(stopEvent => stopEvent.Ticket.ID == _StopTicket.ID).View.Status);
        Assert.Equal("Cancelled", _Events.Last(takeEvent => takeEvent.Ticket.ID == _TakeProfitTicket.ID).View.Status);
        Assert.Equal("The position was closed before the trigger fired.", _Events.Last(takeEvent => takeEvent.Ticket.ID == _TakeProfitTicket.ID).View.Reason);
        Assert.Equal(0, _Portfolio.HeldQuantity(Symbol));
    }

    [Fact]
    public void TakeProfit_StaysArmed_UntilItsPriceIsReached()
    {
        var _Market = NewMarket();
        var _Portfolio = NewPortfolio();

        PlaceOrder(_Market, _Portfolio, PlayerOrderSide.Buy, PlayerOrderType.Market, quantity: 10);
        _Market.Step();
        _Market.DrainPlayerOrderEvents();

        // An unreachable target: the trigger arms and just watches, tick after tick.
        var _TakeProfitTicket = PlaceOrder(
            _Market, _Portfolio, PlayerOrderSide.Sell, PlayerOrderType.TakeProfit, quantity: 10, triggerPrice: 1_000_000m);
        _Market.Step();
        var _ArmingEvents = _Market.DrainPlayerOrderEvents();
        Assert.Equal("Working", _ArmingEvents.Single(armEvent => armEvent.Ticket.ID == _TakeProfitTicket.ID).View.Status);

        _Market.Step();
        Assert.DoesNotContain(_Market.DrainPlayerOrderEvents(), laterEvent => laterEvent.Ticket.ID == _TakeProfitTicket.ID);
        Assert.Equal(10, _Portfolio.HeldQuantity(Symbol));

        // Teardown sweeps it into a Cancelled row — nothing is left claiming to be Working.
        var _SweepEvents = _Market.CancelAllPlayerOrders("Session ended.");
        Assert.Equal("Cancelled", _SweepEvents.Single(sweepEvent => sweepEvent.Ticket.ID == _TakeProfitTicket.ID).View.Status);
    }

    // A quiet, shock-free market (empty catalogue) — the same engine the hub runs, minus news.
    private static SessionMarket NewMarket()
        => new(
            new SessionMarketConfig(
                new SimulationSeed(42UL, 0UL),
                new DateTime(2026, 1, 5, 9, 30, 0, DateTimeKind.Utc),
                TimeSpan.FromSeconds(1)),
            new List<ShockTemplate>());

    private static SessionPortfolioState NewPortfolio()
        => new(Guid.NewGuid(), Guid.NewGuid(), new PlayerRunPolicy(StartingCash, 10_000), StartingCash, realizedPnL: 0m);

    private static PlayerOrderTicket PlaceOrder(
        SessionMarket market,
        SessionPortfolioState portfolio,
        PlayerOrderSide side,
        PlayerOrderType type,
        int quantity,
        decimal? limitPrice = null,
        decimal? triggerPrice = null)
    {
        var _Ticket = new PlayerOrderTicket(portfolio.UserID, portfolio, Symbol, side, type, quantity, limitPrice, triggerPrice);
        market.SubmitPlayerOrder(_Ticket);
        return _Ticket;
    }

    #endregion
}
