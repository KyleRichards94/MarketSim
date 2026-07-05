using MarketSimApi.Application.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Features.Sessions.Join
{
    public sealed record JoinSessionInputPort(Guid sessionId) : IRequest<Result<JoinSessionResponse>>;
}
