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
            var userProfile = new UserProfile
            {
                Id = Guid.NewGuid(),
                DisplayName = request.DisplayName,
                DateOfBirth = request.DateOfBirth!.Value,
                HeightCm = request.HeightCm,
                WeightKg = request.WeightKg,
                ActivityLevel = request.ActivityLevel,
                BodyFatPercentage = request.BodyFatPercentage
            };

            _dbContext.UserProfiles.Add(userProfile);
            _dbContext.SaveChanges();

            var response = ToResponse(userProfile);
            return CreatedAtAction(nameof(GetUserProfile), new { id = response.Id }, response);
        }

        [HttpGet("{id}")]
        [EndpointSummary("Get a user profile by ID.")]
        public IActionResult GetUserProfile(Guid id)
        {
            var userProfile = _dbContext.UserProfiles.SingleOrDefault(u => u.Id == id);
            if (userProfile == null) return NotFound();

            return Ok(ToResponse(userProfile));
        }

        [HttpPut("{id}")]
        [EndpointSummary("Update an existing user profile.")]
        public IActionResult UpdateUserProfile(Guid id, [FromBody] UpdateUserProfileRequest request)
        {
            var userProfile = _dbContext.UserProfiles.SingleOrDefault(u => u.Id == id);
            if (userProfile == null) return NotFound();

            userProfile.DisplayName = request.DisplayName;
            userProfile.DateOfBirth = request.DateOfBirth!.Value;
            userProfile.HeightCm = request.HeightCm;
            userProfile.WeightKg = request.WeightKg;
            userProfile.ActivityLevel = request.ActivityLevel;
            userProfile.BodyFatPercentage = request.BodyFatPercentage;

            _dbContext.SaveChanges();
            return NoContent();
        }

        [HttpDelete("{id}")]
        [EndpointSummary("Delete a user profile by ID.")]
        public IActionResult DeleteUserProfile(Guid id)
        {
            var userProfile = _dbContext.UserProfiles.SingleOrDefault(u => u.Id == id);
            if (userProfile == null) return NotFound();

            _dbContext.UserProfiles.Remove(userProfile);

            _dbContext.SaveChanges();
            return NoContent();
        }

        private static UserProfileResponse ToResponse(UserProfile userProfile) => new()
        {
            Id = userProfile.Id,
            DisplayName = userProfile.DisplayName,
            DateOfBirth = userProfile.DateOfBirth,
            HeightCm = userProfile.HeightCm,
            WeightKg = userProfile.WeightKg,
            ActivityLevel = userProfile.ActivityLevel,
            BodyFatPercentage = userProfile.BodyFatPercentage
        };
    }
}
