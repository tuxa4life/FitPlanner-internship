using FitPlanner.Api.Enums;

namespace FitPlanner.Api.DTOs
{
    public class UserProfileResponse
    {
        public Guid Id { get; set; }
        public string DisplayName { get; set; } = string.Empty;
        public DateOnly DateOfBirth { get; set; }
        public decimal HeightCm { get; set; }
        public decimal WeightKg { get; set; }
        public ActivityLevel ActivityLevel { get; set; }
        public decimal? BodyFatPercentage { get; set; }
    }
}
