using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Implementations;

public class RefreshTokenService(IMarketSimDbContext dbContext, IDateTime dateTimeService, IBase64HashedKeyGenerator randomKeyGenerator) : IRefreshTokenService
{
    #region - - - Fields - - -

    private const int c_RefreshTokenValidPeriod = 5;
    private readonly IMarketSimDbContext DbContext = dbContext;

    #endregion

    #region - - - Methods - - -

    public Task<IssuedRefreshToken> IssueAsync(Guid userId, CancellationToken cancellationToken)
    {
        RefreshToken IssueToken = new RefreshToken()
        {
            UserID = userId,
            ID = new Guid(),
            Base64HashCode = randomKeyGenerator.GenerateRandomHashedKey(),
            CreationTimeUTC = DateTime.UtcNow,
            ExpireyTimeUTC = DateTime.UtcNow.AddDays(RefreshTokenService.c_RefreshTokenValidPeriod)
        };

        this.DbContext.RefreshTokens.Add(IssueToken);
        this.DbContext.SaveChangesAsync();

        return Task.FromResult(new IssuedRefreshToken(IssueToken.Base64HashCode, IssueToken.ExpireyTimeUTC));
    }

    public Task<IssuedRefreshToken> RefreshAsync(RefreshToken token, CancellationToken cancellationToken)
    {
        token.ExpireyTimeUTC = DateTime.UtcNow.AddDays(RefreshTokenService.c_RefreshTokenValidPeriod);

        this.DbContext.RefreshTokens.Update(token);
        this.DbContext.SaveChangesAsync();

        return Task.FromResult(new IssuedRefreshToken(token.Base64HashCode, token.ExpireyTimeUTC));
    }

    #endregion
}
