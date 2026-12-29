using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FitPlanner.Api.DatabaseContext;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Enums;
using Microsoft.EntityFrameworkCore;

namespace FitPlanner.Api.Tests.Integration
{
    public class ApiTests : IClassFixture<ApiFactory>
    {
        private const string Profile = "/api/profiles/me";
        private const string Bmi = "/api/health-metrics/me/bmi";
        private const string Ffmi = "/api/health-metrics/me/ffmi";
        private const string Goal = "/api/goals/me";

        private readonly ApiFactory _factory;

        public ApiTests(ApiFactory factory)
        {
            _factory = factory;
        }

        private static object ProfileBody(decimal weight = 90, decimal height = 180, decimal? bodyFat = null, string dateOfBirth = "1996-01-01", string name = "Test User") =>
            new { displayName = name, dateOfBirth, heightCm = height, weightKg = weight, activityLevel = 2, bodyFatPercentage = bodyFat };

        private static object GoalBody(string type = "LoseWeight", decimal target = 86, int days = 70) =>
            new { goalType = type, targetWeightKg = target, targetDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(days) };

        private async Task<TestUser> CreateUserWithProfileAsync(object? profile = null)
        {
            var user = await _factory.CreateUserAsync();
            await ExpectAsync(HttpStatusCode.Created, user.Client.PostAsJsonAsync(Profile, profile ?? ProfileBody()));
            return user;
        }

        private static async Task<HttpResponseMessage> ExpectAsync(HttpStatusCode expected, Task<HttpResponseMessage> request)
        {
            var response = await request;
            Assert.True(expected == response.StatusCode, $"Expected {expected}, got {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
            return response;
        }

        private static async Task<JsonElement> GetJsonAsync(HttpClient client, string url) =>
            await (await ExpectAsync(HttpStatusCode.OK, client.GetAsync(url))).Content.ReadFromJsonAsync<JsonElement>();

        public static TheoryData<string, string> ProtectedEndpoints => new()
        {
            { "GET", "/api/auth/me" },
            { "POST", Profile }, { "GET", Profile }, { "PUT", Profile }, { "DELETE", Profile },
            { "GET", Bmi }, { "GET", Ffmi },
            { "POST", Goal }, { "GET", Goal }, { "DELETE", Goal }
        };

        private static HttpRequestMessage Request(string method, string url)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), url);
            if (method is "POST" or "PUT") request.Content = JsonContent.Create(url == Goal ? GoalBody() : ProfileBody());
            return request;
        }

        [Theory]
        [MemberData(nameof(ProtectedEndpoints))]
        public async Task ProtectedEndpoint_WithoutValidToken_Returns401(string method, string url)
        {
            var user = await _factory.CreateUserAsync();
            var expired = _factory.CreateToken(user.Id, DateTimeOffset.UtcNow.AddHours(-2));
            var tampered = _factory.CreateToken(user.Id, DateTimeOffset.UtcNow).Split('.');
            tampered[1] = _factory.CreateToken(Guid.NewGuid(), DateTimeOffset.UtcNow).Split('.')[1];

            var client = _factory.CreateHttpsClient();
            foreach (var token in new[] { null, "not-a-token", expired, string.Join('.', tampered) })
            {
                var request = Request(method, url);
                if (token != null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                await ExpectAsync(HttpStatusCode.Unauthorized, client.SendAsync(request));
            }
        }

        [Theory]
        [MemberData(nameof(ProtectedEndpoints))]
        public async Task UserDataEndpoint_ForDeletedAccount_Returns401(string method, string url)
        {
            if (url == "/api/auth/me") return; // FIT-006 contract: 404 when the account is gone.

            var client = _factory.CreateHttpsClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.CreateToken(Guid.NewGuid(), DateTimeOffset.UtcNow));

            await ExpectAsync(HttpStatusCode.Unauthorized, client.SendAsync(Request(method, url)));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-an-email")]
        [InlineData("@gmail.com")]
        public async Task Register_InvalidEmail_Returns400(string email)
        {
            var body = new { email, password = ApiFactory.Password, confirmPassword = ApiFactory.Password };
            await ExpectAsync(HttpStatusCode.BadRequest, _factory.CreateHttpsClient().PostAsJsonAsync("/api/auth/register", body));
        }

        [Fact]
        public async Task Accounts_DuplicateRegistrationAndWrongPasswordAreRejected()
        {
            var user = await _factory.CreateUserAsync();
            var client = _factory.CreateHttpsClient();

            await ExpectAsync(HttpStatusCode.Conflict, client.PostAsJsonAsync("/api/auth/register",
                new { email = user.Email, password = ApiFactory.Password, confirmPassword = ApiFactory.Password }));
            await ExpectAsync(HttpStatusCode.Unauthorized, client.PostAsJsonAsync("/api/auth/login",
                new { email = user.Email, password = "WrongPass123!" }));
            Assert.Equal(user.Email, (await GetJsonAsync(user.Client, "/api/auth/me")).GetProperty("email").GetString());
        }

        [Fact]
        public async Task Profile_UsersOnlySeeAndChangeTheirOwn()
        {
            var a = await CreateUserWithProfileAsync(ProfileBody(80, name: "User A"));
            var b = await CreateUserWithProfileAsync(ProfileBody(70, name: "User B"));

            Assert.Equal("User A", (await GetJsonAsync(a.Client, Profile)).GetProperty("displayName").GetString());
            Assert.Equal("User B", (await GetJsonAsync(b.Client, Profile)).GetProperty("displayName").GetString());

            await ExpectAsync(HttpStatusCode.NoContent, a.Client.PutAsJsonAsync(Profile, ProfileBody(85, name: "User A")));
            Assert.Equal(85m, (await GetJsonAsync(a.Client, Profile)).GetProperty("weightKg").GetDecimal());
            Assert.Equal(70m, (await GetJsonAsync(b.Client, Profile)).GetProperty("weightKg").GetDecimal());

            await ExpectAsync(HttpStatusCode.NoContent, b.Client.DeleteAsync(Profile));
            await ExpectAsync(HttpStatusCode.NotFound, b.Client.GetAsync(Profile));
            await GetJsonAsync(a.Client, Profile);
            await GetJsonAsync(b.Client, "/api/auth/me");

            await ExpectAsync(HttpStatusCode.Created, b.Client.PostAsJsonAsync(Profile, ProfileBody()));
        }

        [Fact]
        public async Task Profile_CreateReturnsLocationAndSecondCreateReturns409()
        {
            var user = await _factory.CreateUserAsync();

            var created = await ExpectAsync(HttpStatusCode.Created, user.Client.PostAsJsonAsync(Profile, ProfileBody()));

            Assert.Equal(Profile, created.Headers.Location!.AbsolutePath);
            await ExpectAsync(HttpStatusCode.Conflict, user.Client.PostAsJsonAsync(Profile, ProfileBody()));
        }

        [Fact]
        public async Task Profile_WithoutProfile_Returns404Everywhere()
        {
            var client = (await _factory.CreateUserAsync()).Client;

            await ExpectAsync(HttpStatusCode.NotFound, client.GetAsync(Profile));
            await ExpectAsync(HttpStatusCode.NotFound, client.PutAsJsonAsync(Profile, ProfileBody()));
            await ExpectAsync(HttpStatusCode.NotFound, client.DeleteAsync(Profile));
            await ExpectAsync(HttpStatusCode.NotFound, client.GetAsync(Bmi));
            await ExpectAsync(HttpStatusCode.NotFound, client.GetAsync(Ffmi));
            await ExpectAsync(HttpStatusCode.NotFound, client.PostAsJsonAsync(Goal, GoalBody()));
        }

        [Fact]
        public async Task Profile_ClientCannotChooseOwnerOrId()
        {
            var a = await CreateUserWithProfileAsync();
            var b = await _factory.CreateUserAsync();
            var forgedId = Guid.NewGuid();
            var body = new
            {
                id = forgedId, ownerId = a.Id, userId = a.Id, applicationUserId = a.Id, isAdmin = true,
                displayName = "User B", dateOfBirth = "1996-01-01", heightCm = 170, weightKg = 70, activityLevel = 1
            };

            await ExpectAsync(HttpStatusCode.Created, b.Client.PostAsJsonAsync(Profile, body));
            await ExpectAsync(HttpStatusCode.NoContent, b.Client.PutAsJsonAsync(Profile, body));

            await using var db = _factory.CreateDbContext();
            var profile = await db.UserProfiles.SingleAsync(p => p.ApplicationUserId == b.Id);
            Assert.NotEqual(forgedId, profile.Id);
            Assert.Equal(1, await db.UserProfiles.CountAsync(p => p.ApplicationUserId == a.Id));
        }

        [Fact]
        public async Task Profile_OldIdRoutesAreGone()
        {
            var a = await CreateUserWithProfileAsync();
            var b = await _factory.CreateUserAsync();
            var url = $"/api/profiles/{(await GetJsonAsync(a.Client, Profile)).GetProperty("id").GetGuid()}";

            foreach (var method in new[] { "GET", "PUT", "DELETE" })
            {
                await ExpectAsync(HttpStatusCode.NotFound, b.Client.SendAsync(Request(method, url)));
            }
            await ExpectAsync(HttpStatusCode.NotFound, b.Client.GetAsync("/api/profiles"));
            await ExpectAsync(HttpStatusCode.NotFound, b.Client.PostAsJsonAsync("/api/profiles", ProfileBody()));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(100)]
        public async Task Profile_BodyFatOnBoundary_Returns400(int bodyFat)
        {
            var user = await CreateUserWithProfileAsync();
            await ExpectAsync(HttpStatusCode.BadRequest, user.Client.PutAsJsonAsync(Profile, ProfileBody(bodyFat: bodyFat)));
            await ExpectAsync(HttpStatusCode.BadRequest, user.Client.PostAsJsonAsync(Profile, ProfileBody(bodyFat: bodyFat)));
        }

        [Fact]
        public async Task Database_EnforcesOneProfileAndOneActiveGoalPerExistingUser()
        {
            var user = await CreateUserWithProfileAsync();
            await ExpectAsync(HttpStatusCode.Created, user.Client.PostAsJsonAsync(Goal, GoalBody()));

            var duplicateProfile = await SaveAndCatchAsync(new UserProfile { ApplicationUserId = user.Id, DisplayName = "Duplicate" });
            var duplicateGoal = await SaveAndCatchAsync(new WeightGoal { ApplicationUserId = user.Id, Status = GoalStatus.Active });
            var unknownOwner = await SaveAndCatchAsync(new UserProfile { ApplicationUserId = Guid.NewGuid(), DisplayName = "Unknown" });

            Assert.True(duplicateProfile.IsUniqueViolation());
            Assert.True(duplicateGoal.IsUniqueViolation());
            Assert.False(unknownOwner.IsUniqueViolation());
        }

        private async Task<DbUpdateException> SaveAndCatchAsync(object entity)
        {
            await using var db = _factory.CreateDbContext();
            db.Add(entity);
            return await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        [Fact]
        public async Task ConcurrentCreates_ProduceOneRecordAndNoServerErrors()
        {
            var user = await _factory.CreateUserAsync();

            foreach (var (url, body) in new[] { (Profile, ProfileBody()), (Goal, GoalBody()) })
            {
                var responses = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => user.Client.PostAsJsonAsync(url, body)));

                Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
                Assert.Equal(5, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
            }
        }

        [Fact]
        public async Task Metrics_UseOwnCurrentProfile()
        {
            var a = await CreateUserWithProfileAsync(ProfileBody(80));
            var b = await CreateUserWithProfileAsync(ProfileBody(100, bodyFat: 30));

            var bmi = await GetJsonAsync(a.Client, Bmi);
            Assert.Equal(24.69m, bmi.GetProperty("bmi").GetDecimal());
            Assert.Equal("HealthyWeight", bmi.GetProperty("category").GetString());

            var missing = await ExpectAsync(HttpStatusCode.Conflict, a.Client.GetAsync(Ffmi));
            Assert.Equal("BODY_FAT_REQUIRED", (await missing.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());

            await ExpectAsync(HttpStatusCode.NoContent, a.Client.PutAsJsonAsync(Profile, ProfileBody(90, bodyFat: 20)));
            Assert.Equal(27.78m, (await GetJsonAsync(a.Client, Bmi)).GetProperty("bmi").GetDecimal());
            Assert.Equal(72m, (await GetJsonAsync(a.Client, Ffmi)).GetProperty("fatFreeMassKg").GetDecimal());
            Assert.Equal(70m, (await GetJsonAsync(b.Client, Ffmi)).GetProperty("fatFreeMassKg").GetDecimal());
        }

        [Fact]
        public async Task Metrics_LegacyZeroHeight_Returns409()
        {
            var user = await CreateUserWithProfileAsync(ProfileBody(bodyFat: 20));
            await using var db = _factory.CreateDbContext();
            await db.UserProfiles.Where(p => p.ApplicationUserId == user.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.HeightCm, 0m));

            await ExpectAsync(HttpStatusCode.Conflict, user.Client.GetAsync(Bmi));
            await ExpectAsync(HttpStatusCode.Conflict, user.Client.GetAsync(Ffmi));
            await ExpectAsync(HttpStatusCode.Conflict, user.Client.PostAsJsonAsync(Goal, GoalBody()));
        }

        [Fact]
        public async Task Goal_LifecycleKeepsHistoryAndStartWeightSnapshot()
        {
            var a = await CreateUserWithProfileAsync();
            var b = await CreateUserWithProfileAsync();

            var created = await ExpectAsync(HttpStatusCode.Created, a.Client.PostAsJsonAsync(Goal, GoalBody()));
            Assert.Equal(Goal, created.Headers.Location!.AbsolutePath);
            await ExpectAsync(HttpStatusCode.Conflict, a.Client.PostAsJsonAsync(Goal, GoalBody()));
            await ExpectAsync(HttpStatusCode.NotFound, b.Client.GetAsync(Goal));
            await ExpectAsync(HttpStatusCode.NotFound, b.Client.DeleteAsync(Goal));

            await ExpectAsync(HttpStatusCode.NoContent, a.Client.PutAsJsonAsync(Profile, ProfileBody(88)));
            var goal = await GetJsonAsync(a.Client, Goal);
            Assert.Equal(90m, goal.GetProperty("startWeightKg").GetDecimal());
            Assert.Equal(0.4m, goal.GetProperty("averageChangeKgPerWeek").GetDecimal());
            Assert.Equal("LoseWeight", goal.GetProperty("goalType").GetString());
            Assert.Equal("Active", goal.GetProperty("status").GetString());

            await ExpectAsync(HttpStatusCode.NoContent, a.Client.DeleteAsync(Goal));
            await ExpectAsync(HttpStatusCode.NotFound, a.Client.GetAsync(Goal));
            await ExpectAsync(HttpStatusCode.NotFound, a.Client.DeleteAsync(Goal));
            await ExpectAsync(HttpStatusCode.Created, a.Client.PostAsJsonAsync(Goal, GoalBody()));

            await using var db = _factory.CreateDbContext();
            var statuses = await db.WeightGoals.Where(g => g.ApplicationUserId == a.Id).Select(g => g.Status).ToListAsync();
            Assert.Equal([GoalStatus.Active, GoalStatus.Cancelled], statuses.Order());
        }

        [Theory]
        [InlineData("GainWeight", 93, 70)]
        [InlineData("MaintainWeight", 90, 70)]
        public async Task Goal_OtherValidTypes_AreCreated(string type, int target, int days)
        {
            var user = await CreateUserWithProfileAsync();
            await ExpectAsync(HttpStatusCode.Created, user.Client.PostAsJsonAsync(Goal, GoalBody(type, target, days)));
        }

        [Theory]
        [InlineData("LoseWeight", 95, 70)]
        [InlineData("GainWeight", 85, 70)]
        [InlineData("LoseWeight", 86, 0)]
        [InlineData("LoseWeight", 86, -1)]
        [InlineData("LoseWeight", 0, 70)]
        [InlineData("Unknown", 86, 70)]
        [InlineData("99", 86, 70)]
        public async Task Goal_InvalidRequest_Returns400(string type, int target, int days)
        {
            var user = await CreateUserWithProfileAsync();
            await ExpectAsync(HttpStatusCode.BadRequest, user.Client.PostAsJsonAsync(Goal, GoalBody(type, target, days)));
            await ExpectAsync(HttpStatusCode.BadRequest, user.Client.PostAsJsonAsync(Goal, new { }));
        }

        [Theory]
        [InlineData(60, 14, "1996-01-01", "REQUIRES_REVIEW")]
        [InlineData(55, 700, "1996-01-01", "REQUIRES_REVIEW")]
        [InlineData(86, 70, "minor", "AGE_RESTRICTED")]
        public async Task Goal_RestrictedScenario_Returns422AndIsNotSaved(int target, int days, string dateOfBirth, string code)
        {
            if (dateOfBirth == "minor") dateOfBirth = DateTime.UtcNow.AddYears(-18).ToString("yyyy-MM-dd");
            var user = await CreateUserWithProfileAsync(ProfileBody(dateOfBirth: dateOfBirth));

            var response = await ExpectAsync(HttpStatusCode.UnprocessableEntity, user.Client.PostAsJsonAsync(Goal, GoalBody(target: target, days: days)));

            Assert.Equal(code, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
            await using var db = _factory.CreateDbContext();
            Assert.False(await db.WeightGoals.AnyAsync(g => g.ApplicationUserId == user.Id));
        }
    }
}
