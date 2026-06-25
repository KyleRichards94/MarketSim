using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Users.Delete
{
    public sealed record DeleteUserInputPort(Guid ID) : IRequest<Result>;
}
