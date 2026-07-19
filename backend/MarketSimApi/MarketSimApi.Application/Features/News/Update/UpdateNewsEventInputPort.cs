using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.News.Update;

public sealed record UpdateNewsEventInputPort(Guid ID, UpsertNewsEvent Event) : IRequest<Result>;
