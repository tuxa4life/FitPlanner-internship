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

        //protected override void OnModelCreating(ModelBuilder modelBuilder)
        //{
        //    modelBuilder.Entity<UserProfile>(entity =>
        //    {
        //        entity.HasKey(e => e.Id);
        //        entity.Property(e => e.DisplayName).IsRequired().HasMaxLength(100);
        //        entity.Property(e => e.DateOfBirth).IsRequired();
        //        entity.Property(e => e.HeightCm).IsRequired().HasPrecision(5, 2);
        //        entity.Property(e => e.WeightKg).IsRequired().HasPrecision(5, 2);
        //        entity.Property(e => e.ActivityLevel).IsRequired();
        //        entity.Property(e => e.BodyFatPercentage).HasPrecision(5, 2);
        //    });
        //}
    }
}
