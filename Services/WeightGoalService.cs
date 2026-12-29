using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Enums;

namespace FitPlanner.Api.Services
{
    public class WeightGoalService : IWeightGoalService
    {
        public GoalEvaluation Evaluate(UserProfile profile, GoalType goalType, decimal targetWeightKg, DateOnly targetDate, DateTime utcNow)
        {
            var today = DateOnly.FromDateTime(utcNow);
            var startWeightKg = profile.WeightKg;

            if (targetWeightKg <= 0)
            {
                return Invalid(nameof(CreateWeightGoalRequest.TargetWeightKg), "Target weight must be positive.");
            }

            if (targetDate <= today)
            {
                return Invalid(nameof(CreateWeightGoalRequest.TargetDate), "Target date must be after the current UTC date.");
            }

            if (startWeightKg <= 0 || profile.HeightCm <= 0)
            {
                return new GoalEvaluation(GoalOutcome.InvalidProfile)
                {
                    Message = "Weight and height must be positive. Update your profile and try again."
                };
            }

            if (BodyFormulas.Age(profile.DateOfBirth, today) < GoalPolicy.MinimumAge)
            {
                return new GoalEvaluation(GoalOutcome.AgeRestricted)
                {
                    Message = $"Weight goals are only supported for users aged {GoalPolicy.MinimumAge} or older. This is a product limitation, not a health assessment."
                };
            }

            var directionError = goalType switch
            {
                GoalType.LoseWeight when targetWeightKg >= startWeightKg => "Target weight must be below the current weight for a LoseWeight goal.",
                GoalType.GainWeight when targetWeightKg <= startWeightKg => "Target weight must be above the current weight for a GainWeight goal.",
                GoalType.MaintainWeight when Math.Abs(targetWeightKg - startWeightKg) > GoalPolicy.MaintainToleranceKg =>
                    FormattableString.Invariant($"Target weight must be within {GoalPolicy.MaintainToleranceKg} kg of the current weight for a MaintainWeight goal."),
                _ => null
            };
            if (directionError is not null)
            {
                return Invalid(nameof(CreateWeightGoalRequest.TargetWeightKg), directionError);
            }

            var averageChange = AverageChange(startWeightKg, targetWeightKg, today, targetDate);
            var targetBmi = BodyFormulas.MassIndex(targetWeightKg, profile.HeightCm);
            var warnings = GetWarnings(goalType, averageChange, targetBmi);

            return new GoalEvaluation(warnings.Count == 0 ? GoalOutcome.Valid : GoalOutcome.RequiresReview)
            {
                Message = warnings.Count == 0
                    ? string.Empty
                    : "This goal requires additional review and was not activated. This is an educational rule, not a medical assessment.",
                AverageChangeKgPerWeek = averageChange,
                TargetBmi = targetBmi,
                Warnings = warnings
            };
        }

        public decimal AverageChangeKgPerWeek(WeightGoal goal) =>
            AverageChange(goal.StartWeightKg, goal.TargetWeightKg, DateOnly.FromDateTime(goal.CreatedAtUtc), goal.TargetDate);

        // Same as change / (days / 7), but dividing once keeps exact threshold values exact.
        private static decimal AverageChange(decimal startWeightKg, decimal targetWeightKg, DateOnly from, DateOnly to) =>
            Math.Abs(targetWeightKg - startWeightKg) * 7m / (to.DayNumber - from.DayNumber);

        private static List<string> GetWarnings(GoalType goalType, decimal averageChange, decimal targetBmi)
        {
            var warnings = new List<string>();

            if (goalType == GoalType.LoseWeight && averageChange > GoalPolicy.MaxLossKgPerWeek)
            {
                warnings.Add(FormattableString.Invariant($"Average loss exceeds {GoalPolicy.MaxLossKgPerWeek} kg per week."));
            }

            if (goalType == GoalType.GainWeight && averageChange > GoalPolicy.MaxGainKgPerWeek)
            {
                warnings.Add(FormattableString.Invariant($"Average gain exceeds {GoalPolicy.MaxGainKgPerWeek} kg per week."));
            }

            if (goalType == GoalType.LoseWeight && targetBmi < GoalPolicy.MinimumTargetBmi)
            {
                warnings.Add(FormattableString.Invariant($"Target weight results in a BMI below {GoalPolicy.MinimumTargetBmi}."));
            }

            return warnings;
        }

        private static GoalEvaluation Invalid(string field, string message) =>
            new(GoalOutcome.InvalidRequest) { Field = field, Message = message };
    }
}
