using System.Text.Json.Serialization;

namespace FitPlanner.Api.Enums
{
    [JsonConverter(typeof(JsonStringEnumConverter<BmiCategory>))]
    public enum BmiCategory
    {
        Underweight,
        HealthyWeight,
        Overweight,
        Obesity
    }
}
