using FitPlanner.Api.Enums;
using System.ComponentModel.DataAnnotations;

namespace FitPlanner.Api.Entities
{
    public class UserProfile
    {
        [Key]
        public Guid Id { get; set; }

        // Null only for profiles created before accounts existed; the API never exposes those.
        public Guid? ApplicationUserId { get; set; }
        public ApplicationUser? ApplicationUser { get; set; }

        [Required]
        [MaxLength(100)]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        [NotInFuture]
        public DateOnly DateOfBirth { get; set; }

        [Required]
        [Range(0, 300)]
        public decimal HeightCm { get; set; }

        [Required]
        [Range(0, 300)]
        public decimal WeightKg { get; set; }

        [EnumDataType(typeof(ActivityLevel))]
        public ActivityLevel ActivityLevel { get; set; }

        [Range(0, 100)]
        public decimal? BodyFatPercentage { get; set; }
    }
}
