using MarketSimApi.Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Features.Users.Get
{
    public sealed record GetUsersInputPort(Guid? ID, List<Guid>? IDs) : IRequest<Result<GetUsersResponse>>;
}
