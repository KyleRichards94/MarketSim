using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Users.Update;

public sealed record UpdateUserInputPort(
    Guid ID,
    string UserName,
    string Email,
    string? FirstName,
    string? LastName,
    string? Bio) : IRequest<Result>;
