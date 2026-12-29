using FitPlanner.Api.DTOs;
using FitPlanner.Api.Entities;
using FitPlanner.Api.Enums;

namespace FitPlanner.Api.Services
{
    public class HealthMetricsService : IHealthMetricsService
    {
        private const string BmiNote = "BMI is a screening metric, not a medical diagnosis. It does not distinguish between muscle, fat and bone mass.";
        private const string MinorNote = " Adult categories do not apply under age 20; an age-specific method is required.";
        private const string FfmiNote = "Estimate based on user-provided body-fat percentage.";
        private const string InvalidMeasurementsMessage = "Weight and height must be positive. Update your profile and try again.";

        private readonly TimeProvider _timeProvider;

        public HealthMetricsService(TimeProvider timeProvider)
        {
            _timeProvider = timeProvider;
        }

        public MetricResult<BmiResponse> CalculateBmi(UserProfile profile)
        {
            if (!HasValidMeasurements(profile))
            {
                return MetricResult<BmiResponse>.Failure(ErrorCodes.InvalidProfileData, InvalidMeasurementsMessage);
            }

            var bmi = BodyFormulas.MassIndex(profile.WeightKg, profile.HeightCm);
            var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
            var isAdult = BodyFormulas.Age(profile.DateOfBirth, today) >= BodyFormulas.AdultAge;

            return MetricResult<BmiResponse>.Success(new BmiResponse
            {
                WeightKg = profile.WeightKg,
                HeightCm = profile.HeightCm,
                Bmi = BodyFormulas.Round(bmi),
                Category = isAdult ? Categorize(bmi) : null,
                Note = isAdult ? BmiNote : BmiNote + MinorNote
            });
        }

        public MetricResult<FfmiResponse> CalculateFfmi(UserProfile profile)
        {
            if (!HasValidMeasurements(profile))
            {
                return MetricResult<FfmiResponse>.Failure(ErrorCodes.InvalidProfileData, InvalidMeasurementsMessage);
            }

            if (profile.BodyFatPercentage is not decimal bodyFat)
            {
                return MetricResult<FfmiResponse>.Failure(ErrorCodes.BodyFatRequired,
                    "Update your profile with body-fat percentage before calculating FFMI.");
            }

            if (bodyFat <= 0 || bodyFat >= 100)
            {
                return MetricResult<FfmiResponse>.Failure(ErrorCodes.InvalidProfileData,
                    "Body-fat percentage must be greater than 0 and less than 100. Update your profile and try again.");
            }

            var fatMass = profile.WeightKg * (bodyFat / 100m);
            var fatFreeMass = profile.WeightKg - fatMass;

            return MetricResult<FfmiResponse>.Success(new FfmiResponse
            {
                WeightKg = profile.WeightKg,
                HeightCm = profile.HeightCm,
                BodyFatPercentage = bodyFat,
                FatMassKg = BodyFormulas.Round(fatMass),
                FatFreeMassKg = BodyFormulas.Round(fatFreeMass),
                Ffmi = BodyFormulas.Round(BodyFormulas.MassIndex(fatFreeMass, profile.HeightCm)),
                Note = FfmiNote
            });
        }

        private static bool HasValidMeasurements(UserProfile profile) => profile.WeightKg > 0 && profile.HeightCm > 0;

        private static BmiCategory Categorize(decimal bmi) => bmi switch
        {
            < BodyFormulas.HealthyBmiMinimum => BmiCategory.Underweight,
            < BodyFormulas.OverweightBmiMinimum => BmiCategory.HealthyWeight,
            < BodyFormulas.ObesityBmiMinimum => BmiCategory.Overweight,
            _ => BmiCategory.Obesity
        };
    }
}
