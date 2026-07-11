namespace MarketSimApi.Application.Simulation;

// A market participant: an id plus a pluggable strategy. Kept deliberately thin so all the
// interesting behaviour lives in the ITradingStrategy implementation it carries.
public sealed class TradingBot(string id, ITradingStrategy strategy)
{
    #region - - - Fields - - -

    private readonly ITradingStrategy Strategy = strategy;

    #endregion

    #region - - - Properties - - -

    public string Id { get; } = id;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Act(MarketView market, TickContext context) => this.Strategy.Decide(market, context);

    #endregion
}
