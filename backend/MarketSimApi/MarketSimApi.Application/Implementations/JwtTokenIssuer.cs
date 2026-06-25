using MarketSimApi.Application.Abstractions;
using MarketSimApi.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Implementations
{
    public class JwtTokenIssuer(IDateTime dateTime, IOptions<JwtOptions> options) : IJwtTokenIssuer
    {

        private readonly IDateTime DateTime = dateTime;
        private readonly JwtOptions Jwt = options.Value;

        public AccessToken Issue(User user)
        {
            var _SecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Jwt.SigningKey));
            var _Credentials = new SigningCredentials(_SecurityKey, SecurityAlgorithms.HmacSha256);

            var _Claims = new List<Claim>(){
                new Claim(JwtRegisteredClaimNames.Sub, user.UserName),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()), 
                new Claim("roles", String.Join(", ", user.Roles.Select(u => u.Name)))
            };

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

    }
}
