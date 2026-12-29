namespace FitPlanner.Api.DTOs
{
    public class GoalReviewResponse : ErrorResponse
    {
        public decimal AverageChangeKgPerWeek { get; set; }
        public decimal TargetBmi { get; set; }
        public IReadOnlyList<string> Warnings { get; set; } = [];
    }
}
