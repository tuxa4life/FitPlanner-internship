using FitPlanner.Api.Entities;
using FitPlanner.Api.Enums;

namespace FitPlanner.Api.Services
{
    public interface IWeightGoalService
    {
        GoalEvaluation Evaluate(UserProfile profile, GoalType goalType, decimal targetWeightKg, DateOnly targetDate, DateTime utcNow);
        decimal AverageChangeKgPerWeek(WeightGoal goal);
    }
}
