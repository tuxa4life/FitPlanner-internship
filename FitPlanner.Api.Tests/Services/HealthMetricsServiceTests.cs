using FitPlanner.Api.Entities;
using FitPlanner.Api.Enums;
using FitPlanner.Api.Services;
using Microsoft.Extensions.Time.Testing;

namespace FitPlanner.Api.Tests.Services
{
    public class HealthMetricsServiceTests
    {
        private static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly AdultBirthDate = new(1996, 1, 1);

        private readonly HealthMetricsService _service = new(new FakeTimeProvider(Now));

        private static UserProfile Profile(decimal weightKg, decimal heightCm, decimal? bodyFat = null, DateOnly? dateOfBirth = null) => new()
        {
            WeightKg = weightKg,
            HeightCm = heightCm,
            BodyFatPercentage = bodyFat,
            DateOfBirth = dateOfBirth ?? AdultBirthDate
        };

        [Theory]
        [InlineData(80, 180, 24.69, BmiCategory.HealthyWeight)]
        [InlineData(90, 180, 27.78, BmiCategory.Overweight)]
        public void CalculateBmi_ReturnsRoundedValueAndCategory(decimal weight, decimal height, decimal expected, BmiCategory category)
        {
            var result = _service.CalculateBmi(Profile(weight, height));

            Assert.Null(result.Error);
            Assert.Equal(expected, result.Value!.Bmi);
            Assert.Equal(category, result.Value.Category);
        }

        // At 200 cm the BMI is exactly weight / 4.
        [Theory]
        [InlineData(74, BmiCategory.HealthyWeight)]
        [InlineData(100, BmiCategory.Overweight)]
        [InlineData(120, BmiCategory.Obesity)]
        public void CalculateBmi_ExactThreshold_BelongsToUpperCategory(decimal weight, BmiCategory category)
        {
            Assert.Equal(category, _service.CalculateBmi(Profile(weight, 200)).Value!.Category);
        }

        [Theory]
        [InlineData(73.99, 18.5, BmiCategory.Underweight)]
        [InlineData(99.99, 25, BmiCategory.HealthyWeight)]
        [InlineData(119.99, 30, BmiCategory.Overweight)]
        public void CalculateBmi_JustBelowThreshold_IsClassifiedBeforeRounding(decimal weight, decimal roundedBmi, BmiCategory category)
        {
            var result = _service.CalculateBmi(Profile(weight, 200)).Value!;

            Assert.Equal(roundedBmi, result.Bmi);
            Assert.Equal(category, result.Category);
        }

        [Theory]
        [InlineData(0, 180)]
        [InlineData(80, 0)]
        [InlineData(-1, 180)]
        public void Calculate_NonPositiveMeasurements_ReturnsError(decimal weight, decimal height)
        {
            var profile = Profile(weight, height, 20);

            Assert.Equal(ErrorCodes.InvalidProfileData, _service.CalculateBmi(profile).Error!.Code);
            Assert.Equal(ErrorCodes.InvalidProfileData, _service.CalculateFfmi(profile).Error!.Code);
        }

        [Fact]
        public void CalculateBmi_AdultCategoriesStartOnTwentiethBirthday()
        {
            var birthdayToday = _service.CalculateBmi(Profile(80, 180, dateOfBirth: new DateOnly(2006, 6, 15))).Value!;
            var birthdayTomorrow = _service.CalculateBmi(Profile(80, 180, dateOfBirth: new DateOnly(2006, 6, 16))).Value!;

            Assert.Equal(BmiCategory.HealthyWeight, birthdayToday.Category);
            Assert.Null(birthdayTomorrow.Category);
            Assert.Equal(24.69m, birthdayTomorrow.Bmi);
            Assert.Contains("age-specific", birthdayTomorrow.Note);
        }

        [Fact]
        public void CalculateFfmi_ReturnsBodyComposition()
        {
            var result = _service.CalculateFfmi(Profile(80, 180, 20)).Value!;

            Assert.Equal(16m, result.FatMassKg);
            Assert.Equal(64m, result.FatFreeMassKg);
            Assert.Equal(19.75m, result.Ffmi);
        }

        [Fact]
        public void CalculateFfmi_UnknownBodyFat_ReturnsErrorWhileBmiStillWorks()
        {
            var profile = Profile(80, 180);

            var ffmi = _service.CalculateFfmi(profile);

            Assert.Null(ffmi.Value);
            Assert.Equal(ErrorCodes.BodyFatRequired, ffmi.Error!.Code);
            Assert.NotNull(_service.CalculateBmi(profile).Value);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(100)]
        public void CalculateFfmi_BodyFatOnBoundary_ReturnsError(decimal bodyFat)
        {
            Assert.Equal(ErrorCodes.InvalidProfileData, _service.CalculateFfmi(Profile(80, 180, bodyFat)).Error!.Code);
        }

        [Theory]
        [InlineData(0.01, 0.01, 79.99)]
        [InlineData(99.99, 79.99, 0.01)]
        public void CalculateFfmi_BodyFatJustInsideBoundary_IsCalculated(decimal bodyFat, decimal fatMass, decimal fatFreeMass)
        {
            var result = _service.CalculateFfmi(Profile(80, 180, bodyFat)).Value!;

            Assert.Equal(fatMass, result.FatMassKg);
            Assert.Equal(fatFreeMass, result.FatFreeMassKg);
        }
    }
}
