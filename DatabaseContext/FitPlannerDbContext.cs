using FitPlanner.Api.Entities;
using FitPlanner.Api.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FitPlanner.Api.DatabaseContext
{
    public class FitPlannerDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
    {
        public FitPlannerDbContext(DbContextOptions<FitPlannerDbContext> options)
            : base(options)
        {
        }

        public DbSet<UserProfile> UserProfiles { get; set; }
        public DbSet<WeightGoal> WeightGoals { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<UserProfile>(profile =>
            {
                profile.HasOne(p => p.ApplicationUser)
                    .WithOne(u => u.Profile)
                    .HasForeignKey<UserProfile>(p => p.ApplicationUserId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Cascade);

                profile.HasIndex(p => p.ApplicationUserId)
                    .IsUnique()
                    .HasFilter("[ApplicationUserId] IS NOT NULL");
            });

            builder.Entity<WeightGoal>(goal =>
            {
                goal.Property(g => g.GoalType).HasConversion<string>().HasMaxLength(20);
                goal.Property(g => g.Status).HasConversion<string>().HasMaxLength(20);
                goal.Property(g => g.StartWeightKg).HasPrecision(18, 2);
                goal.Property(g => g.TargetWeightKg).HasPrecision(18, 2);

                goal.HasOne(g => g.ApplicationUser)
                    .WithMany(u => u.WeightGoals)
                    .HasForeignKey(g => g.ApplicationUserId)
                    .IsRequired()
                    .OnDelete(DeleteBehavior.Cascade);

                goal.HasIndex(g => g.ApplicationUserId)
                    .IsUnique()
                    .HasDatabaseName("IX_WeightGoals_ApplicationUserId_Active")
                    .HasFilter($"[Status] = '{nameof(GoalStatus.Active)}'");
            });
        }
    }
}
