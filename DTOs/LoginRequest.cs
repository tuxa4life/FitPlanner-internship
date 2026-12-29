using System.ComponentModel.DataAnnotations;

namespace FitPlanner.Api.DTOs
{
    public class LoginRequest
    {
        [Required]
        [ValidateEmail]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }
}
