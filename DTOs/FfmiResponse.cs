namespace FitPlanner.Api.DTOs
{
    public class FfmiResponse
    {
        public decimal WeightKg { get; set; }
        public decimal HeightCm { get; set; }
        public decimal BodyFatPercentage { get; set; }
        public decimal FatMassKg { get; set; }
        public decimal FatFreeMassKg { get; set; }
        public decimal Ffmi { get; set; }
        public string Note { get; set; } = string.Empty;
    }
}
