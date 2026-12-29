namespace FitPlanner.Api.Services
{
    public static class BodyFormulas
    {
        public const int AdultAge = 20;
        public const decimal HealthyBmiMinimum = 18.5m;
        public const decimal OverweightBmiMinimum = 25m;
        public const decimal ObesityBmiMinimum = 30m;

        
        public static decimal MassIndex(decimal massKg, decimal heightCm)
        {
            var heightMeters = heightCm / 100m;
            return massKg / (heightMeters * heightMeters);
        }

        public static int Age(DateOnly dateOfBirth, DateOnly today)
        {
            var age = today.Year - dateOfBirth.Year;
            return dateOfBirth > today.AddYears(-age) ? age - 1 : age;
        }

        public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
