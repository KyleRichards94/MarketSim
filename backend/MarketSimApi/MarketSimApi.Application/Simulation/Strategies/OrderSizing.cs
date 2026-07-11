namespace MarketSimApi.Application.Simulation.Strategies;

// Shared sizing arithmetic: order quantity grows linearly with the tick's simulated span, so a
// day-per-tick session carries a day's worth of volume per tick.
internal static class OrderSizing
{
    #region - - - Methods - - -

    public static int ScaleToSpan(double baseQuantity, double volumeScale)
        => Math.Max(1, (int)Math.Ceiling(baseQuantity * volumeScale));

    #endregion
}
