using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Enums;
using FitPlanner.Api.Services;

namespace FitPlanner.Api.Tests.Services
{
    public class WeightGoalServiceTests
    {
        private static readonly DateTime UtcNow = new(2026, 6, 15, 23, 59, 0, DateTimeKind.Utc);
        private static readonly DateOnly Today = new(2026, 6, 15);

        private readonly WeightGoalService _service = new();

        private GoalEvaluation Evaluate(GoalType type, decimal start, decimal target, int days, decimal height = 180, DateOnly? dateOfBirth = null)
        {
            var profile = new UserProfile { WeightKg = start, HeightCm = height, DateOfBirth = dateOfBirth ?? new DateOnly(1996, 1, 1) };
            return _service.Evaluate(profile, type, target, Today.AddDays(days), UtcNow);
        }

        [Theory]
        [InlineData(GoalType.LoseWeight, 90, 86, 0.4)]
        [InlineData(GoalType.GainWeight, 70, 73, 0.3)]
        [InlineData(GoalType.MaintainWeight, 80, 80, 0)]
        public void Evaluate_ReasonableGoalInTenWeeks_IsValid(GoalType type, decimal start, decimal target, decimal weeklyChange)
        {
            var result = Evaluate(type, start, target, 70);

            Assert.Equal(GoalOutcome.Valid, result.Outcome);
            Assert.Equal(weeklyChange, result.AverageChangeKgPerWeek);
        }

        [Theory]
        [InlineData(GoalType.LoseWeight, 80, 81)]
        [InlineData(GoalType.LoseWeight, 80, 80)]
        [InlineData(GoalType.GainWeight, 80, 79)]
        [InlineData(GoalType.GainWeight, 80, 80)]
        [InlineData(GoalType.MaintainWeight, 80, 80.11)]
        [InlineData(GoalType.MaintainWeight, 80, 79.89)]
        [InlineData(GoalType.LoseWeight, 80, 0)]
        public void Evaluate_TargetDoesNotMatchGoalType_IsInvalid(GoalType type, decimal start, decimal target)
        {
            var result = Evaluate(type, start, target, 70);

            Assert.Equal(GoalOutcome.InvalidRequest, result.Outcome);
            Assert.Equal(nameof(CreateWeightGoalRequest.TargetWeightKg), result.Field);
        }

        [Theory]
        [InlineData(80.1)]
        [InlineData(79.9)]
        public void Evaluate_MaintainWithinTolerance_IsValid(decimal target)
        {
            Assert.Equal(GoalOutcome.Valid, Evaluate(GoalType.MaintainWeight, 80, target, 70).Outcome);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Evaluate_TargetDateNotInFuture_IsInvalid(int days)
        {
            var result = Evaluate(GoalType.LoseWeight, 90, 86, days);

            Assert.Equal(GoalOutcome.InvalidRequest, result.Outcome);
            Assert.Equal(nameof(CreateWeightGoalRequest.TargetDate), result.Field);
        }

        [Fact]
        public void Evaluate_TargetDateTomorrow_IsAccepted()
        {
            Assert.Equal(GoalOutcome.Valid, Evaluate(GoalType.MaintainWeight, 80, 80, 1).Outcome);
        }

        [Theory]
        [InlineData(GoalType.LoseWeight, 90, 82.8, GoalOutcome.Valid)]
        [InlineData(GoalType.LoseWeight, 90, 82.79, GoalOutcome.RequiresReview)]
        [InlineData(GoalType.GainWeight, 70, 74, GoalOutcome.Valid)]
        [InlineData(GoalType.GainWeight, 70, 74.01, GoalOutcome.RequiresReview)]
        public void Evaluate_WeeklyRateLimit_IsInclusiveOverEightWeeks(GoalType type, decimal start, decimal target, GoalOutcome expected)
        {
            Assert.Equal(expected, Evaluate(type, start, target, 56).Outcome);
        }

        [Fact]
        public void Evaluate_DurationIsNotRoundedToWholeWeeks()
        {
            // 0.9 kg in 6 days is 1.05 kg per week.
            var result = Evaluate(GoalType.LoseWeight, 90, 89.1m, 6);

            Assert.Equal(GoalOutcome.RequiresReview, result.Outcome);
            Assert.Equal(1.05m, result.AverageChangeKgPerWeek);
        }

        [Fact]
        public void Evaluate_ExtremeLoss_ReportsRateAndNeedsReview()
        {
            var result = Evaluate(GoalType.LoseWeight, 90, 60, 14);

            Assert.Equal(GoalOutcome.RequiresReview, result.Outcome);
            Assert.Equal(15m, result.AverageChangeKgPerWeek);
            Assert.NotEmpty(result.Warnings);
        }

        // At 200 cm a BMI of 18.5 is exactly 74 kg.
        [Theory]
        [InlineData(74, GoalOutcome.Valid)]
        [InlineData(73.99, GoalOutcome.RequiresReview)]
        public void Evaluate_TargetBmiLimit(decimal target, GoalOutcome expected)
        {
            Assert.Equal(expected, Evaluate(GoalType.LoseWeight, 76, target, 365, height: 200).Outcome);
        }

        [Fact]
        public void Evaluate_AgeLimit_StartsOnTwentiethBirthday()
        {
            Assert.Equal(GoalOutcome.Valid, Evaluate(GoalType.LoseWeight, 90, 86, 70, dateOfBirth: Today.AddYears(-20)).Outcome);
            Assert.Equal(GoalOutcome.AgeRestricted, Evaluate(GoalType.LoseWeight, 90, 86, 70, dateOfBirth: Today.AddYears(-20).AddDays(1)).Outcome);
        }

        [Theory]
        [InlineData(0, 180)]
        [InlineData(90, 0)]
        public void Evaluate_CorruptProfile_DoesNotThrow(decimal weight, decimal height)
        {
            Assert.Equal(GoalOutcome.InvalidProfile, Evaluate(GoalType.LoseWeight, weight, 60, 70, height).Outcome);
        }
    }
}
