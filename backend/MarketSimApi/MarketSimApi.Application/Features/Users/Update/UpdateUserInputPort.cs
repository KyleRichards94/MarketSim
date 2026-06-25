using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Users.Update
{
    public sealed record UpdateUserInputPort(Guid ID, string UserName, string Email) : IRequest<Result>;
}
