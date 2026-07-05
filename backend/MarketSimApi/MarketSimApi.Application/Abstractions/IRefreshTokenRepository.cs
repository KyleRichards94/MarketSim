using MarketSimApi.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Abstractions
{
    
    public interface IRefreshTokenRepository
    {
        Task<RefreshToken?> FindRefreshTokenByHashedTokenAsync(string refreshToken, CancellationToken cancellationToken);
        Task RemoveRefreshToken(RefreshToken refreshToken, CancellationToken cancellationToken);
    }

}
