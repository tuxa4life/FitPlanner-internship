namespace FitPlanner.Api.Services
{
    public enum GoalOutcome
    {
        Valid,
        InvalidRequest,
        InvalidProfile,
        AgeRestricted,
        RequiresReview
    }

    public record GoalEvaluation(GoalOutcome Outcome)
    {
        public string Message { get; init; } = string.Empty;

        public string Field { get; init; } = string.Empty;

        public decimal AverageChangeKgPerWeek { get; init; }
        public decimal TargetBmi { get; init; }
        public IReadOnlyList<string> Warnings { get; init; } = [];
    }
}
