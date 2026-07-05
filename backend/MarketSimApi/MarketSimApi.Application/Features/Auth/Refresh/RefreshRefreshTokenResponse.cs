using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Features.Auth.Refresh
{
    public sealed record RefreshRefreshTokenResponse(
      string AccessToken,
      DateTime AccessTokenExpiresAt,
      string RefreshToken,
      DateTime RefreshTokenExpiresAt);
}
