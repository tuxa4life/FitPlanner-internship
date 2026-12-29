using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FitPlanner.Api.Tests.Integration
{
    public class MigrationTests
    {
        [Fact]
        public async Task OwnershipMigration_KeepsExistingProfilesWithoutOwner()
        {
            await using var db = TestDatabase.CreateContext(TestDatabase.NewConnectionString());
            try
            {
                await db.GetService<IMigrator>().MigrateAsync("AddIdentity");
                var firstId = Guid.NewGuid();
                var secondId = Guid.NewGuid();
                foreach (var id in new[] { firstId, secondId })
                {
                    await db.Database.ExecuteSqlAsync($"INSERT INTO UserProfiles (Id, DisplayName, DateOfBirth, HeightCm, WeightKg, ActivityLevel) VALUES ({id}, 'Legacy', '1990-01-01', 180, 80, 1)");
                }

                await db.Database.MigrateAsync();

                var profiles = await db.UserProfiles.AsNoTracking().ToListAsync();
                Assert.Equal(new[] { firstId, secondId }.Order(), profiles.Select(p => p.Id).Order());
                Assert.All(profiles, p => Assert.Null(p.ApplicationUserId));
                Assert.All(profiles, p => Assert.Equal(80m, p.WeightKg));
            }
            finally
            {
                await db.Database.EnsureDeletedAsync();
            }
        }
    }
}
