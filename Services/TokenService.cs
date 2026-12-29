using System.Security.Claims;
using System.Text;
using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FitPlanner.Api.Services
{
    public class TokenService : ITokenService
    {
        private readonly JwtOptions _options;
        private readonly TimeProvider _timeProvider;

        public TokenService(IOptions<JwtOptions> options, TimeProvider timeProvider)
        {
            _options = options.Value;
            _timeProvider = timeProvider;
        }

        public LoginResponse CreateAccessToken(ApplicationUser user)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var expiresAtUtc = now.AddMinutes(_options.ExpirationMinutes);

            var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey)); 

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            };
            if (!string.IsNullOrEmpty(user.Email))
            {
                claims.Add(new Claim(JwtRegisteredClaimNames.Email, user.Email));
            }

            var descriptor = new SecurityTokenDescriptor
            {
                Issuer = _options.Issuer,
                Audience = _options.Audience,
                IssuedAt = now,
                Expires = expiresAtUtc,
                Subject = new ClaimsIdentity(claims),
                SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)
            };

            var accessToken = new JsonWebTokenHandler().CreateToken(descriptor);

            return new LoginResponse
            {
                AccessToken = accessToken,
                TokenType = "Bearer",
                ExpiresAtUtc = expiresAtUtc
            };
        }
    }
}
