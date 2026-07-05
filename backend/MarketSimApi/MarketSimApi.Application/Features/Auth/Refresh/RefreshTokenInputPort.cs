using MarketSimApi.Application.Common;
using MarketSimApi.Application.Features.Auth.Login;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Features.Auth.Refresh
{
    public sealed record RefreshTokenInputPort(string refreshToken) : IRequest<Result<RefreshRefreshTokenResponse>>;
   
}
