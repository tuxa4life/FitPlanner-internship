using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;

namespace FitPlanner.Api.Services
{
    public interface IHealthMetricsService
    {
        MetricResult<BmiResponse> CalculateBmi(UserProfile profile);
        MetricResult<FfmiResponse> CalculateFfmi(UserProfile profile);
    }
}
