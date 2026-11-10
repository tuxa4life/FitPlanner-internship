using FitPlanner.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace FitPlanner.Api.DatabaseContext
{
    public class FitPlannerDbContext : DbContext
    {
        public FitPlannerDbContext(DbContextOptions<FitPlannerDbContext> options)
            : base(options)
        {
        }

        public DbSet<UserProfile> UserProfiles { get; set; }
    }
}
