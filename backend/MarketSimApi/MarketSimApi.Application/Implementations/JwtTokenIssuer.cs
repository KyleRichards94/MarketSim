using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Auth;
using MarketSimApi.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace MarketSimApi.Application.Implementations;

public class JwtTokenIssuer(IDateTime dateTime, IOptions<JwtOptions> options) : IJwtTokenIssuer
{
    #region - - - Fields - - -

    private readonly IDateTime DateTime = dateTime;
    private readonly JwtOptions Jwt = options.Value;

    #endregion

    #region - - - Methods - - -

    public AccessToken Issue(User user)
    {
        var _SecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Jwt.SigningKey));
        var _Credentials = new SigningCredentials(_SecurityKey, SecurityAlgorithms.HmacSha256);

        var _Claims = new List<Claim>(){
            new Claim(JwtRegisteredClaimNames.Sub, user.UserName),
            new Claim(JwtClaimTypes.Uid, user.ID.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        // One ClaimTypes.Role claim PER role — not a single comma-joined string. This is the
        // shape [Authorize(Roles = "Admin")] / IsInRole read (RoleClaimType defaults to
        // ClaimTypes.Role); a joined "roles" claim would make role checks silently fail.
        foreach (var _Role in user.Roles)
            _Claims.Add(new Claim(ClaimTypes.Role, _Role.Name));

        var _Expiry = DateTime.UtcNow().AddMinutes(Jwt.ExpiryMinutes);

        var _Jwt = new JwtSecurityToken(
            issuer: Jwt.Issuer,
            audience: Jwt.Audience,
            claims: _Claims,
            notBefore: DateTime.UtcNow(),
            expires: _Expiry,
            signingCredentials: _Credentials
        );

        var _Token = new JwtSecurityTokenHandler().WriteToken(_Jwt);

        return new AccessToken(_Token, _Expiry);
    }

    #endregion
}
