using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MarketSimApi.Application.Implementations.Repositories;

public sealed class RefreshTokenRepository(IMarketSimDbContext marketSimDbContext, IDateTime dateTime) : IRefreshTokenRepository
{
    #region - - - Methods - - -

    public async Task<RefreshToken?> FindRefreshTokenByHashedTokenAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var _RefreshToken = await marketSimDbContext.RefreshTokens.FirstOrDefaultAsync(rt => rt.Base64HashCode == refreshToken, cancellationToken);

        if (_RefreshToken is not null)
        {
            if (_RefreshToken.ExpireyTimeUTC <= dateTime.UtcNow())
            {
                marketSimDbContext.RefreshTokens.Remove(_RefreshToken);
                await marketSimDbContext.SaveChangesAsync(cancellationToken);
                return null;
            }

            return _RefreshToken;
        }

        return null;
    }

    public async Task RemoveRefreshToken(RefreshToken refreshToken, CancellationToken cancellationToken)
    {
        marketSimDbContext.RefreshTokens.Remove(refreshToken);
        await marketSimDbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion
}
