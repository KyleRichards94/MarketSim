namespace MarketSimApi.Application.Simulation.Strategies;

// Shared sizing arithmetic. A tick is a fixed quantum of market activity, so order quantities
// are NOT scaled by time any more — a fractional conviction multiple just rounds up to a whole
// number of shares.
internal static class OrderSizing
{
    #region - - - Methods - - -

    public static int Whole(double baseQuantity) => Math.Max(1, (int)Math.Ceiling(baseQuantity));

    #endregion
}
