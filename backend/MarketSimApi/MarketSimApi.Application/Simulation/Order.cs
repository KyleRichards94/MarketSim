namespace MarketSimApi.Application.Simulation;

// A single limit order living in the book. Remaining is decremented as the order fills;
// when it reaches zero the order is fully executed and leaves the book.
public sealed class Order(long id, string botId, OrderSide side, decimal price, int quantity, DateTime placedAt)
{
    #region - - - Properties - - -

    public long Id { get; } = id;

    public string BotId { get; } = botId;

    public OrderSide Side { get; } = side;

    public decimal Price { get; } = price;

    public int Quantity { get; } = quantity;

    public int Remaining { get; set; } = quantity;

    public DateTime PlacedAt { get; } = placedAt;

    #endregion
}
