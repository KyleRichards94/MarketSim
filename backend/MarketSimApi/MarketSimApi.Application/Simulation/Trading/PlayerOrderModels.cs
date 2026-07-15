using MarketSimApi.Application.Simulation.Portfolios;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Simulation.Trading;

// One order's state on the wire — streamed to the OWNING user only, as "OrderUpdate", every
// time the order's state advances. Enums ride as strings (like OrderView) so the client needs
// no mapping; tick stamps let the client pin fills to the charts.
public sealed record PlayerOrderView(
    Guid OrderID,
    string Symbol,
    string Side,
    string Type,
    string Status,
    int Quantity,
    int FilledQuantity,
    decimal? AverageFillPrice,
    decimal? LimitPrice,
    decimal? TriggerPrice,
    string? Reason,
    long PlacedAtTick,
    DateTime PlacedSimTime,
    long? CompletedAtTick,
    DateTime? CompletedSimTime);

// One state change the market produced for a player order: the ticket it happened to, the
// point-in-time view to stream to its owner, and — when a fill moved money — the post-fill
// balances to write through to the portfolio row. The session loop turns Ticket into the
// order-log row (it knows the session id; the market deliberately doesn't).
public sealed record PlayerOrderEvent(
    PlayerOrderTicket Ticket,
    PlayerOrderView View,
    PortfolioBalance? Balance);

public sealed record PortfolioBalance(Guid PortfolioID, decimal Cash, decimal RealizedPnL);

// One player order's full lifecycle, from hub validation to its terminal row. Created on the
// hub thread, handed to the instrument through a queue, and from then on touched only by the
// sim loop inside Step() — the same tick method that runs the bots.
public sealed class PlayerOrderTicket
{
    #region - - - Constructors - - -

    public PlayerOrderTicket(
        Guid userId,
        SessionPortfolioState portfolio,
        string symbol,
        PlayerOrderSide side,
        PlayerOrderType type,
        int quantity,
        decimal? limitPrice,
        decimal? triggerPrice)
    {
        this.ID = Guid.NewGuid();
        this.UserID = userId;
        this.Portfolio = portfolio;
        this.Symbol = symbol;
        this.Side = side;
        this.Type = type;
        this.Quantity = quantity;
        this.LimitPrice = limitPrice;
        this.TriggerPrice = triggerPrice;
        this.PlacedAtUtc = DateTime.UtcNow;
    }

    #endregion

    #region - - - Properties - - -

    public Guid ID { get; }
    public Guid UserID { get; }
    public SessionPortfolioState Portfolio { get; }
    public string Symbol { get; }
    public PlayerOrderSide Side { get; }
    public PlayerOrderType Type { get; }
    public int Quantity { get; }
    public decimal? LimitPrice { get; }
    public decimal? TriggerPrice { get; }

    public PlayerOrderStatus Status { get; private set; } = PlayerOrderStatus.Working;
    public int FilledQuantity { get; private set; }
    public string? Reason { get; private set; }

    public long PlacedAtTick { get; private set; }
    public DateTime PlacedSimTime { get; private set; }
    public DateTime PlacedAtUtc { get; }
    public long? CompletedAtTick { get; private set; }
    public DateTime? CompletedSimTime { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    public int RemainingQuantity => this.Quantity - this.FilledQuantity;

    public decimal? AverageFillPrice
        => this.FilledQuantity == 0 ? null : Math.Round(this.m_FilledNotional / this.FilledQuantity, 4);

    // --- Book-side runtime state, owned by the instrument on the sim thread ---

    // The live book order carrying this ticket's remainder (null while a trigger is armed or
    // once the ticket is terminal). Its Remaining says how much is still resting.
    public Order? BookOrder { get; set; }

    // The escrow price: buys reserved cash at this price per share (fills below it refund
    // the difference), sells use it only as their submitted limit.
    public decimal ReservationPrice { get; set; }

    private decimal m_FilledNotional;

    #endregion

    #region - - - Methods - - -

    public void MarkPlaced(long tickIndex, DateTime simTime)
    {
        this.PlacedAtTick = tickIndex;
        this.PlacedSimTime = simTime;
    }

    public void RecordFill(int quantity, decimal notional)
    {
        this.FilledQuantity += quantity;
        this.m_FilledNotional += notional;
    }

    public void Complete(PlayerOrderStatus terminalStatus, string? reason, long tickIndex, DateTime simTime)
    {
        this.Status = terminalStatus;
        this.Reason = reason;
        this.CompletedAtTick = tickIndex;
        this.CompletedSimTime = simTime;
        this.CompletedAtUtc = DateTime.UtcNow;
        this.BookOrder = null;
    }

    public PlayerOrderView ToView()
        => new(
            this.ID, this.Symbol, this.Side.ToString(), this.Type.ToString(), this.Status.ToString(),
            this.Quantity, this.FilledQuantity, this.AverageFillPrice,
            this.LimitPrice, this.TriggerPrice, this.Reason,
            this.PlacedAtTick, this.PlacedSimTime, this.CompletedAtTick, this.CompletedSimTime);

    public PlayerOrder ToRow(Guid sessionId)
        => new()
        {
            ID = this.ID,
            PortfolioID = this.Portfolio.PortfolioID,
            SessionID = sessionId,
            UserID = this.UserID,
            Symbol = this.Symbol,
            Side = this.Side,
            Type = this.Type,
            Status = this.Status,
            Quantity = this.Quantity,
            FilledQuantity = this.FilledQuantity,
            AverageFillPrice = this.AverageFillPrice,
            LimitPrice = this.LimitPrice,
            TriggerPrice = this.TriggerPrice,
            Reason = this.Reason,
            PlacedAtTick = this.PlacedAtTick,
            PlacedSimTime = this.PlacedSimTime,
            PlacedAtUtc = this.PlacedAtUtc,
            CompletedAtTick = this.CompletedAtTick,
            CompletedSimTime = this.CompletedSimTime,
            CompletedAtUtc = this.CompletedAtUtc,
        };

    #endregion
}
