using System.Text;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Options;
using FitPlanner.Api.Services;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace FitPlanner.Api.Tests.Services
{
    public class TokenServiceTests
    {
        private const string SigningKey = "testtesttesttesttesttesttesttest";
        private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        private readonly JwtOptions _options = new()
        {
            Issuer = "FitPlanner.Tests",
            Audience = "FitPlanner.Tests.Client",
            ExpirationMinutes = 60,
            SigningKey = SigningKey
        };

        private readonly ApplicationUser _user = new()
        {
            Id = Guid.NewGuid(),
            Email = "user@example.com"
        };

        private TokenService CreateService() => new(MsOptions.Create(_options), new FakeTimeProvider(Now));

        private TokenValidationParameters CreateValidationParameters(string signingKey) => new()
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateIssuer = true,
            ValidIssuer = _options.Issuer,
            ValidateAudience = true,
            ValidAudience = _options.Audience,
            ValidateLifetime = false
        };

        [Fact]
        public void CreateAccessToken_ReturnsBearerTokenType()
        {
            var result = CreateService().CreateAccessToken(_user);

            Assert.Equal("Bearer", result.TokenType);
            Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        }

        [Fact]
        public void CreateAccessToken_ExpiresAfterConfiguredMinutes()
        {
            var result = CreateService().CreateAccessToken(_user);

            Assert.Equal(Now.UtcDateTime.AddMinutes(_options.ExpirationMinutes), result.ExpiresAtUtc);
        }

        [Fact]
        public void CreateAccessToken_ContainsExpectedClaims()
        {
            var result = CreateService().CreateAccessToken(_user);
            var token = new JsonWebTokenHandler().ReadJsonWebToken(result.AccessToken);

            Assert.Equal(_user.Id.ToString(), token.Subject);
            Assert.Equal(_user.Email, token.GetClaim(JwtRegisteredClaimNames.Email).Value);
            Assert.Equal(_options.Issuer, token.Issuer);
            Assert.Contains(_options.Audience, token.Audiences);
            Assert.Equal(Now.UtcDateTime, token.IssuedAt);
            Assert.Equal(result.ExpiresAtUtc, token.ValidTo);
        }

        [Fact]
        public async Task CreateAccessToken_IsValidWithSameSigningKey()
        {
            var result = CreateService().CreateAccessToken(_user);
            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(result.AccessToken, CreateValidationParameters(SigningKey));

            Assert.True(validation.IsValid, validation.Exception?.Message);
        }

        [Fact]
        public async Task CreateAccessToken_IsInvalidWithDifferentSigningKey()
        {
            var result = CreateService().CreateAccessToken(_user);

            var validation = await new JsonWebTokenHandler().ValidateTokenAsync(result.AccessToken, CreateValidationParameters("Lorem-ipsum-dolor-sit-amet-consectetur-adipiscing-elit"));

            Assert.False(validation.IsValid);
        }
    }
}
