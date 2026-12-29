namespace FitPlanner.Api.DTOs
{
    public class CurrentUserResponse
    {
        public Guid Id { get; set; }
        public string Email { get; set; } = string.Empty;
    }
}
