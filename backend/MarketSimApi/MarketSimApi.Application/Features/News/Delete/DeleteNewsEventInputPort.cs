using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.News.Delete;

public sealed record DeleteNewsEventInputPort(Guid ID) : IRequest<Result>;
