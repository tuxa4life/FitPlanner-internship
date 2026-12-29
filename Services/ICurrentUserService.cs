using System.Security.Claims;

namespace FitPlanner.Api.Services
{
    public interface ICurrentUserService
    {
        Task<Guid?> GetUserIdAsync(ClaimsPrincipal principal);
    }
}
