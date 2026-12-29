using System.ComponentModel.DataAnnotations;
using System.Text;

namespace FitPlanner.Api.Options
{
    public class JwtOptions : IValidatableObject
    {
        public const string SectionName = "Jwt";
        public const int MinimumKeyBytes = 32;

        [Required]
        public string Issuer { get; set; } = string.Empty;

        [Required]
        public string Audience { get; set; } = string.Empty;

        [Range(1, 1440)]
        public int ExpirationMinutes { get; set; }

        [Required]
        public string SigningKey { get; set; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Encoding.UTF8.GetByteCount(SigningKey) < MinimumKeyBytes)
            {
                yield return new ValidationResult($"SigningKey must be at least {MinimumKeyBytes} bytes.", new[] { nameof(SigningKey) });
            }
        }
    }
}
