namespace FitPlanner.Api.Services
{
    public static class GoalPolicy
    {
        public const int MinimumAge = BodyFormulas.AdultAge;
        public const decimal MaxLossKgPerWeek = 0.9m;
        public const decimal MaxGainKgPerWeek = 0.5m;
        public const decimal MinimumTargetBmi = BodyFormulas.HealthyBmiMinimum;
        public const decimal MaintainToleranceKg = 0.1m;
    }
}
