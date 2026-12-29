using FitPlanner.Api.Enums;

namespace FitPlanner.Api.Entities
{
    public class WeightGoal
    {
        public Guid Id { get; set; }

        public Guid ApplicationUserId { get; set; }
        public ApplicationUser? ApplicationUser { get; set; }

        public GoalType GoalType { get; set; }

        public decimal StartWeightKg { get; set; }
        public decimal TargetWeightKg { get; set; }

        public DateTime CreatedAtUtc { get; set; }
        public DateOnly TargetDate { get; set; }
        public GoalStatus Status { get; set; }
    }
}
