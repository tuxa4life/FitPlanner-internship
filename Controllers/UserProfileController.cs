using FitPlanner.Api.DatabaseContext;
using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FitPlanner.Api.Controllers
{
    [Route("api/profiles")]
    [ApiController]
    public class UserProfileController : ControllerBase
    {
        private readonly FitPlannerDbContext _dbContext;

        public UserProfileController(FitPlannerDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpPost]
        [EndpointSummary("Create a new user profile.")]
        public IActionResult CreateUserProfile([FromBody] CreateUserProfileRequest request)
        {
            UserProfileResponse response = new UserProfileResponse
            {
                Id = Guid.NewGuid(),
                DisplayName = request.DisplayName,
                DateOfBirth = request.DateOfBirth!.Value,
                HeightCm = request.HeightCm,
                WeightKg = request.WeightKg,
                ActivityLevel = request.ActivityLevel,
                BodyFatPercentage = request.BodyFatPercentage
            };

            _dbContext.UserProfiles.Add(new UserProfile
            {
                Id = response.Id,
                DisplayName = response.DisplayName,
                DateOfBirth = response.DateOfBirth,
                HeightCm = response.HeightCm,
                WeightKg = response.WeightKg,
                ActivityLevel = response.ActivityLevel,
                BodyFatPercentage = response.BodyFatPercentage
            });

            _dbContext.SaveChanges();
            return CreatedAtAction(nameof(GetUserProfile), new { id = response.Id }, response);
        }

        [HttpGet("{id}")]
        [EndpointSummary("Get a user profile by ID.")]
        public IActionResult GetUserProfile(Guid id)
        {
            var userProfile = _dbContext.UserProfiles.Find(id);
            if (userProfile == null)
            {
                return NotFound();
            }
            var response = new UserProfileResponse
            {
                Id = userProfile.Id,
                DisplayName = userProfile.DisplayName,
                DateOfBirth = userProfile.DateOfBirth,
                HeightCm = userProfile.HeightCm,
                WeightKg = userProfile.WeightKg,
                ActivityLevel = userProfile.ActivityLevel,
                BodyFatPercentage = userProfile.BodyFatPercentage
            };
            return Ok(response);
        }
    }
}
