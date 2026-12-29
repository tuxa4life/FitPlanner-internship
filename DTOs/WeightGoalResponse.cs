using FitPlanner.Api.Enums;

namespace FitPlanner.Api.DTOs
{
    public class WeightGoalResponse
    {
        public Guid Id { get; set; }
        public GoalType GoalType { get; set; }
        public decimal StartWeightKg { get; set; }
        public decimal TargetWeightKg { get; set; }
        public DateOnly TargetDate { get; set; }
        public decimal AverageChangeKgPerWeek { get; set; }
        public GoalStatus Status { get; set; }
        public string Note { get; set; } = string.Empty;
    }
}
