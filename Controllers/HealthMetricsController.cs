using FitPlanner.Api.DatabaseContext;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitPlanner.Api.Controllers
{
    [Authorize]
    [Route("api/health-metrics/me")]
    [ApiController]
    public class HealthMetricsController : ControllerBase
    {
        private readonly FitPlannerDbContext _dbContext;
        private readonly ICurrentUserService _currentUser;
        private readonly IHealthMetricsService _healthMetrics;

        public HealthMetricsController(FitPlannerDbContext dbContext, ICurrentUserService currentUser, IHealthMetricsService healthMetrics)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
            _healthMetrics = healthMetrics;
        }

        [HttpGet("bmi")]
        [EndpointSummary("Calculate the current user's BMI.")]
        public Task<IActionResult> GetMyBmi() => CalculateAsync(_healthMetrics.CalculateBmi);

        [HttpGet("ffmi")]
        [EndpointSummary("Calculate the current user's FFMI. Requires body-fat percentage.")]
        public Task<IActionResult> GetMyFfmi() => CalculateAsync(_healthMetrics.CalculateFfmi);

        private async Task<IActionResult> CalculateAsync<T>(Func<UserProfile, MetricResult<T>> calculate) where T : class
        {
            if (await _currentUser.GetUserIdAsync(User) is not Guid userId) return Unauthorized();

            var profile = await _dbContext.UserProfiles.AsNoTracking().SingleOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (profile == null) return NotFound();

            var result = calculate(profile);
            return result.Error is null ? Ok(result.Value) : Conflict(result.Error);
        }
    }
}
