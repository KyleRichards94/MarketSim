using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.News.Update;

public sealed record UpdateNewsEventInputPort(
    Guid ID,
    string Sector,
    string Headline,
    string Details,
    string Forecasts,
    string ExpertOpinions,
    ShockDirection Direction,
    decimal Magnitude,
    int DurationSeconds,
    IReadOnlyDictionary<string, double> FlowOn) : IRequest<Result>;
