using System.ComponentModel.DataAnnotations;
using FitPlanner.Api.Enums;

namespace FitPlanner.Api.DTOs
{
    public class CreateWeightGoalRequest
    {
        [Required(ErrorMessage = "Goal type is required.")]
        [EnumDataType(typeof(GoalType), ErrorMessage = "Goal type is invalid.")]
        public GoalType? GoalType { get; set; }

        [Required(ErrorMessage = "Target weight is required.")]
        [Range(typeof(decimal), "0.01", "500", ParseLimitsInInvariantCulture = true, ErrorMessage = "Target weight must be greater than 0 and at most 500 kg.")]
        [MaxDecimalPlaces(2, ErrorMessage = "Target weight cannot have more than 2 decimal places.")]
        public decimal? TargetWeightKg { get; set; }

        [Required(ErrorMessage = "Target date is required.")]
        public DateOnly? TargetDate { get; set; }
    }
}
