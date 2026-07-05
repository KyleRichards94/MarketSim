namespace MarketSimApi.Domain.Entities;

public class TradingSession
{
    #region - - - Properties - - -

    public Guid ID { get; set; }
    public DateTime StartedAt { get; set; }

    #endregion
}
