using FitPlanner.Api.DTOs;

namespace FitPlanner.Api.Services
{
    public record MetricResult<T>(T? Value, ErrorResponse? Error) where T : class
    {
        public static MetricResult<T> Success(T value) => new(value, null);
        public static MetricResult<T> Failure(string code, string message) =>
            new(null, new ErrorResponse { Code = code, Message = message });
    }
}
