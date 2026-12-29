using FitPlanner.Api.DatabaseContext;
using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitPlanner.Api.Controllers
{
    [Authorize]
    [Route("api/profiles/me")]
    [ApiController]
    public class UserProfileController : ControllerBase
    {
        private const string DuplicateProfileMessage = "You already have a profile.";

        private readonly FitPlannerDbContext _dbContext;
        private readonly ICurrentUserService _currentUser;

        public UserProfileController(FitPlannerDbContext dbContext, ICurrentUserService currentUser)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
        }

        [HttpPost]
        [EndpointSummary("Create the current user's profile.")]
        public async Task<IActionResult> CreateMyProfile([FromBody] CreateUserProfileRequest request)
        {
            if (await _currentUser.GetUserIdAsync(User) is not Guid userId) return Unauthorized();

            if (await _dbContext.UserProfiles.AnyAsync(p => p.ApplicationUserId == userId))
            {
                return Problem(DuplicateProfileMessage, statusCode: StatusCodes.Status409Conflict);
            }

            var userProfile = new UserProfile
            {
                Id = Guid.NewGuid(),
                ApplicationUserId = userId,
                DisplayName = request.DisplayName,
                DateOfBirth = request.DateOfBirth!.Value,
                HeightCm = request.HeightCm,
                WeightKg = request.WeightKg,
                ActivityLevel = request.ActivityLevel,
                BodyFatPercentage = request.BodyFatPercentage
            };

            _dbContext.UserProfiles.Add(userProfile);
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                // A concurrent request created the profile after the check above.
                return Problem(DuplicateProfileMessage, statusCode: StatusCodes.Status409Conflict);
            }

            return CreatedAtAction(nameof(GetMyProfile), ToResponse(userProfile));
        }

        [HttpGet]
        [EndpointSummary("Get the current user's profile.")]
        public async Task<IActionResult> GetMyProfile()
        {
            if (await _currentUser.GetUserIdAsync(User) is not Guid userId) return Unauthorized();

            var userProfile = await FindProfileAsync(userId);
            if (userProfile == null) return NotFound();

            return Ok(ToResponse(userProfile));
        }

        [HttpPut]
        [EndpointSummary("Update the current user's profile.")]
        public async Task<IActionResult> UpdateMyProfile([FromBody] UpdateUserProfileRequest request)
        {
            if (await _currentUser.GetUserIdAsync(User) is not Guid userId) return Unauthorized();

            var userProfile = await FindProfileAsync(userId);
            if (userProfile == null) return NotFound();

            userProfile.DisplayName = request.DisplayName;
            userProfile.DateOfBirth = request.DateOfBirth!.Value;
            userProfile.HeightCm = request.HeightCm;
            userProfile.WeightKg = request.WeightKg;
            userProfile.ActivityLevel = request.ActivityLevel;
            userProfile.BodyFatPercentage = request.BodyFatPercentage;

            await _dbContext.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete]
        [EndpointSummary("Delete the current user's profile. The account is kept.")]
        public async Task<IActionResult> DeleteMyProfile()
        {
            if (await _currentUser.GetUserIdAsync(User) is not Guid userId) return Unauthorized();

            var userProfile = await FindProfileAsync(userId);
            if (userProfile == null) return NotFound();

            _dbContext.UserProfiles.Remove(userProfile);

            await _dbContext.SaveChangesAsync();
            return NoContent();
        }

        private Task<UserProfile?> FindProfileAsync(Guid userId) =>
            _dbContext.UserProfiles.SingleOrDefaultAsync(p => p.ApplicationUserId == userId);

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
