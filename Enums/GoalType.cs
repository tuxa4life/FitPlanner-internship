using System.Text.Json.Serialization;

namespace FitPlanner.Api.Enums
{
    [JsonConverter(typeof(JsonStringEnumConverter<GoalType>))]
    public enum GoalType
    {
        LoseWeight,
        GainWeight,
        MaintainWeight
    }
}
