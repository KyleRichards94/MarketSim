namespace MarketSimApi.Application.Features.Portfolios.GetSessionOrders
{
    // The caller's order log for one session, in tick order — every order they placed with
    // its full lifecycle outcome. PlacedAtTick doubles as the anti-cheat ActionLog key: a
    // headless re-run of the session's seed can replay these rows at their recorded ticks and
    // re-derive the resulting account. Enums ride as strings, mirroring the live wire shape.
    public sealed record GetSessionOrdersResponse(
        Guid PortfolioID,
        Guid SessionID,
        IReadOnlyList<SessionOrderBody> Orders);

    public sealed record SessionOrderBody(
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
        DateTime PlacedAtUtc,
        long? CompletedAtTick,
        DateTime? CompletedSimTime,
        DateTime? CompletedAtUtc);
}
