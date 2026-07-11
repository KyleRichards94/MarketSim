using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.News.Get;

// Fetch a single event by ID, all events in a sector, or (when both are null) the whole catalogue.
public sealed record GetNewsEventsInputPort(Guid? ID, string? Sector) : IRequest<Result<GetNewsEventsResponse>>;
