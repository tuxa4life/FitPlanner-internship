using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;

namespace FitPlanner.Api.Services
{
    public interface ITokenService
    {
        LoginResponse CreateAccessToken(ApplicationUser user);
    }
}
