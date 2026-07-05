using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Features.Sessions.Join
{
    public sealed record JoinSessionResponse(Guid SessionID, DateTime StartedAt);
}
