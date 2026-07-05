using MarketSimApi.Application.Abstractions;

namespace MarketSimApi.Application.Implementations;

internal class DateTimeService : IDateTime
{
    #region - - - Methods - - -

    public DateTime UtcNow() => DateTime.UtcNow;

    #endregion
}
