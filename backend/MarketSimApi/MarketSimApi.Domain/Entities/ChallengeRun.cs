namespace MarketSimApi.Domain.Entities;

// One user's finalized, scoreable run of a published game-type — written once when the
// session's tick budget is spent. BaselineDigest is denormalised so a re-published market
// forks a fresh board.
public class ChallengeRun
{
    #region - - - Properties - - -

    public Guid ID { get; set; }
    public Guid SessionID { get; set; }
    public Guid DefinitionID { get; set; }
    public Guid UserID { get; set; }
    public Guid PortfolioID { get; set; }
    public string BaselineDigest { get; set; } = string.Empty;

    public decimal StartingCash { get; set; }
    public decimal FinalEquity { get; set; }
    public decimal RealizedPnL { get; set; }
    public int TradesUsed { get; set; }

    public long FinalTickIndex { get; set; }
    public DateTime CompletedAtUtc { get; set; }

    #endregion
}
