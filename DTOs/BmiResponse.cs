using FitPlanner.Api.Enums;

namespace FitPlanner.Api.DTOs
{
    public class BmiResponse
    {
        public decimal WeightKg { get; set; }
        public decimal HeightCm { get; set; }
        public decimal Bmi { get; set; }
        public BmiCategory? Category { get; set; }
        public string Note { get; set; } = string.Empty;
    }
}
