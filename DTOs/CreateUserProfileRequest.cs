using FitPlanner.Api.Enums;
using System.ComponentModel.DataAnnotations;

namespace FitPlanner.Api.DTOs
{
    public class CreateUserProfileRequest
    {
        [Required(ErrorMessage = "Display name is required.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Display name must be between 2 and 100 characters.")]
        public string DisplayName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Date of birth is required.")]
        [NotInFuture(ErrorMessage = "Date of birth cannot be in the future.")]
        [AgeRange(ErrorMessage = "Age must be between 13 and 105 years.")]
        public DateOnly? DateOfBirth { get; set; }

        [Range(50, 250, ErrorMessage = "Height must be between 50 and 250 cm.")]
        [MaxDecimalPlaces(2, ErrorMessage = "Height cannot have more than 2 decimal places.")]
        public decimal HeightCm { get; set; }

        [Range(20, 500, ErrorMessage = "Weight must be between 20 and 500 kg.")]
        [MaxDecimalPlaces(2, ErrorMessage = "Weight cannot have more than 2 decimal places.")]
        public decimal WeightKg { get; set; }

        [EnumDataType(typeof(ActivityLevel), ErrorMessage = "Activity level is invalid.")]
        public ActivityLevel ActivityLevel { get; set; }

        [Range(typeof(decimal), "0.01", "99.99", ParseLimitsInInvariantCulture = true, ErrorMessage = "Body fat percentage must be greater than 0 and less than 100.")]
        [MaxDecimalPlaces(2, ErrorMessage = "Body fat percentage cannot have more than 2 decimal places.")]
        public decimal? BodyFatPercentage { get; set; }
    }
}
