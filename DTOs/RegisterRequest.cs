using System.ComponentModel.DataAnnotations;

namespace FitPlanner.Api.DTOs
{
    public class RegisterRequest
    {
        [Required]
        [ValidateEmail]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
