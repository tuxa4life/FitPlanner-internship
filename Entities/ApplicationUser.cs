using Microsoft.AspNetCore.Identity;

namespace FitPlanner.Api.Entities
{
    public class ApplicationUser : IdentityUser<Guid>
    {
        public UserProfile? Profile { get; set; }
        public ICollection<WeightGoal> WeightGoals { get; set; } = new List<WeightGoal>();
    }
}
