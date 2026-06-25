using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Users.Create
{
    public sealed record CreateUserInputPort(string UserName, string Email, string Password) : IRequest<Result>;
}
