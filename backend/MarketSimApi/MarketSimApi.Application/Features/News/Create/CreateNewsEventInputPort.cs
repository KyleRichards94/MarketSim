using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.News.Create;

public sealed record CreateNewsEventInputPort(UpsertNewsEvent Event) : IRequest<Result>;
