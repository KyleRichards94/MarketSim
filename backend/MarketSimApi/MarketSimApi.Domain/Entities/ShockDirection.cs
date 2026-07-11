namespace MarketSimApi.Domain.Entities;

// Which way a news shock pushes price. Values double as the sign applied to the magnitude.
public enum ShockDirection
{
    Bearish = -1,
    Bullish = 1,
}
