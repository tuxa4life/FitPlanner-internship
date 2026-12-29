using FitPlanner.Api.DatabaseContext;
using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Enums;
using FitPlanner.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitPlanner.Api.Controllers
{
    [Authorize]
    [Route("api/goals/me")]
    [ApiController]
    public class WeightGoalController : ControllerBase
    {
        private const string DuplicateGoalMessage = "You already have an active goal. Cancel it before creating a new one.";
        private const string GoalNote = "Educational estimate; not medical clearance.";

        private readonly FitPlannerDbContext _dbContext;
        private readonly ICurrentUserService _currentUser;
        private readonly IWeightGoalService _goalService;
        private readonly TimeProvider _timeProvider;

        public WeightGoalController(FitPlannerDbContext dbContext, ICurrentUserService currentUser, IWeightGoalService goalService, TimeProvider timeProvider)
        {
            _dbContext = dbContext;
            _currentUser = currentUser;
            _goalService = goalService;
            _timeProvider = timeProvider;
        }

        [HttpPost]
        [EndpointSummary("Create a weight goal for the current user.")]
        public async Task<IActionResult> CreateMyGoal([FromBody] CreateWeightGoalRequest request)
        {
            if (await _currentUser.GetUserIdAsync(User) is not Guid userId) return Unauthorized();

            var profile = await _dbContext.UserProfiles.AsNoTracking().SingleOrDefaultAsync(p => p.ApplicationUserId == userId);
            if (profile == null) return NotFound();

            var utcNow = _timeProvider.GetUtcNow().UtcDateTime;
            var evaluation = _goalService.Evaluate(profile, request.GoalType!.Value, request.TargetWeightKg!.Value, request.TargetDate!.Value, utcNow);
            if (evaluation.Outcome != GoalOutcome.Valid) return ToErrorResult(evaluation);

            if (await FindActiveGoalAsync(userId) != null)
            {
                return Problem(DuplicateGoalMessage, statusCode: StatusCodes.Status409Conflict);
            }

            var goal = new WeightGoal
            {
                Id = Guid.NewGuid(),
                ApplicationUserId = userId,
                GoalType = request.GoalType.Value,
                StartWeightKg = profile.WeightKg,
                TargetWeightKg = request.TargetWeightKg.Value,
                CreatedAtUtc = utcNow,
                TargetDate = request.TargetDate.Value,
                Status = GoalStatus.Active
            };

            _dbContext.WeightGoals.Add(goal);
            try
            {
                await _dbContext.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.IsUniqueViolation())
            {
                // A concurrent request created an active goal after the check above.
                return Problem(DuplicateGoalMessage, statusCode: StatusCodes.Status409Conflict);
            }

            return CreatedAtAction(nameof(GetMyGoal), ToResponse(goal));
        }

        [HttpGet]
        [EndpointSummary("Get the current user's active weight goal.")]
        public async Task<IActionResult> GetMyGoal()
        {
            if (await _currentUser.GetUserIdAsync(User) is not Guid userId) return Unauthorized();

            var goal = await FindActiveGoalAsync(userId);
            if (goal == null) return NotFound();

            return Ok(ToResponse(goal));
        }

        [HttpDelete]
        [EndpointSummary("Cancel the current user's active weight goal. The goal is kept as history.")]
        public async Task<IActionResult> CancelMyGoal()
        {
            if (await _currentUser.GetUserIdAsync(User) is not Guid userId) return Unauthorized();

            var goal = await FindActiveGoalAsync(userId);
            if (goal == null) return NotFound();

            goal.Status = GoalStatus.Cancelled;

            await _dbContext.SaveChangesAsync();
            return NoContent();
        }

        private Task<WeightGoal?> FindActiveGoalAsync(Guid userId) =>
            _dbContext.WeightGoals.SingleOrDefaultAsync(g => g.ApplicationUserId == userId && g.Status == GoalStatus.Active);

        private IActionResult ToErrorResult(GoalEvaluation evaluation)
        {
            switch (evaluation.Outcome)
            {
                case GoalOutcome.InvalidRequest:
                    ModelState.AddModelError(evaluation.Field, evaluation.Message);
                    return ValidationProblem(ModelState);
                case GoalOutcome.InvalidProfile:
                    return Conflict(new ErrorResponse { Code = ErrorCodes.InvalidProfileData, Message = evaluation.Message });
                case GoalOutcome.AgeRestricted:
                    return UnprocessableEntity(new ErrorResponse { Code = ErrorCodes.AgeRestricted, Message = evaluation.Message });
                case GoalOutcome.RequiresReview:
                    return UnprocessableEntity(new GoalReviewResponse
                    {
                        Code = ErrorCodes.RequiresReview,
                        Message = evaluation.Message,
                        AverageChangeKgPerWeek = BodyFormulas.Round(evaluation.AverageChangeKgPerWeek),
                        TargetBmi = BodyFormulas.Round(evaluation.TargetBmi),
                        Warnings = evaluation.Warnings
                    });
                default:
                    throw new InvalidOperationException($"Unexpected goal outcome: {evaluation.Outcome}.");
            }
        }

        private WeightGoalResponse ToResponse(WeightGoal goal) => new()
        {
            Id = goal.Id,
            GoalType = goal.GoalType,
            StartWeightKg = goal.StartWeightKg,
            TargetWeightKg = goal.TargetWeightKg,
            TargetDate = goal.TargetDate,
            AverageChangeKgPerWeek = BodyFormulas.Round(_goalService.AverageChangeKgPerWeek(goal)),
            Status = goal.Status,
            Note = GoalNote
        };
    }
}
