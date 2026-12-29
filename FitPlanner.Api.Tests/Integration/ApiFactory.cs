using System.Net.Http.Headers;
using System.Net.Http.Json;
using FitPlanner.Api.DatabaseContext;
using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Options;
using FitPlanner.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace FitPlanner.Api.Tests.Integration
{
    // Runs the real API against its own LocalDB database, which is dropped afterwards.
    public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public const string Password = "TrainingPass123!";
        private readonly string _connectionString = TestDatabase.NewConnectionString();

        private readonly JwtOptions _jwt = new()
        {
            Issuer = "FitPlanner.Tests",
            Audience = "FitPlanner.Tests.Client",
            ExpirationMinutes = 30,
            SigningKey = "integration-tests-only-signing-key-000000"
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:DefaultConnection", _connectionString);
            builder.UseSetting("Jwt:Issuer", _jwt.Issuer);
            builder.UseSetting("Jwt:Audience", _jwt.Audience);
            builder.UseSetting("Jwt:ExpirationMinutes", _jwt.ExpirationMinutes.ToString());
            builder.UseSetting("Jwt:SigningKey", _jwt.SigningKey);
        }

        public async Task InitializeAsync()
        {
            await using var db = CreateDbContext();
            await db.Database.MigrateAsync();
        }

        async Task IAsyncLifetime.DisposeAsync()
        {
            await using (var db = CreateDbContext())
            {
                await db.Database.EnsureDeletedAsync();
            }
            await DisposeAsync();
        }

        public FitPlannerDbContext CreateDbContext() => TestDatabase.CreateContext(_connectionString);

        public HttpClient CreateHttpsClient() => CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        public async Task<TestUser> CreateUserAsync()
        {
            var email = $"test-{Guid.NewGuid():N}@gmail.com";
            var client = CreateHttpsClient();

            var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password, confirmPassword = Password });
            register.EnsureSuccessStatusCode();
            var account = await register.Content.ReadFromJsonAsync<RegisterResponse>();

            var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
            login.EnsureSuccessStatusCode();
            var token = await login.Content.ReadFromJsonAsync<LoginResponse>();

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);
            return new TestUser(account!.Id, email, client);
        }

        public string CreateToken(Guid userId, DateTimeOffset issuedAt) =>
            new TokenService(MsOptions.Create(_jwt), new FakeTimeProvider(issuedAt))
                .CreateAccessToken(new ApplicationUser { Id = userId, Email = "token@gmail.com" }).AccessToken;
    }

    public record TestUser(Guid Id, string Email, HttpClient Client);

    public static class TestDatabase
    {
        public static string NewConnectionString() =>
            $@"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=FitPlannerTests_{Guid.NewGuid():N};Integrated Security=True";

        public static FitPlannerDbContext CreateContext(string connectionString) =>
            new(new DbContextOptionsBuilder<FitPlannerDbContext>().UseSqlServer(connectionString).Options);
    }
}
