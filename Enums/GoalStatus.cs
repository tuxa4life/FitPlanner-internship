using System.Text.Json.Serialization;

namespace FitPlanner.Api.Enums
{
    [JsonConverter(typeof(JsonStringEnumConverter<GoalStatus>))]
    public enum GoalStatus
    {
        Active,
        Completed,
        Cancelled
    }
}
