using System.Security.Claims;
using FitPlanner.Api.DatabaseContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;

namespace FitPlanner.Api.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly FitPlannerDbContext _dbContext;

        public CurrentUserService(FitPlannerDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<Guid?> GetUserIdAsync(ClaimsPrincipal principal)
        {
            if (!Guid.TryParse(principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var userId))
            {
                return null;
            }

            return await _dbContext.Users.AnyAsync(u => u.Id == userId) ? userId : null;
        }
    }
}
