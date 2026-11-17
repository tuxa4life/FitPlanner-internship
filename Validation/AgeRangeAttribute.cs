using System.ComponentModel.DataAnnotations;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class AgeRangeAttribute : ValidationAttribute
{
    public int MinAge { get; }
    public int MaxAge { get; }

    public AgeRangeAttribute(int minAge = 13, int maxAge = 105)
        : base("Age must be between {1} and {2} years.")
    {
        if (minAge > maxAge)
            throw new ArgumentException("minAge cannot be greater than maxAge.");

        MinAge = minAge;
        MaxAge = maxAge;
    }

    public override string FormatErrorMessage(string name) => string.Format(ErrorMessageString, name, MinAge, MaxAge);

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is null) return ValidationResult.Success;
        if (value is not DateOnly dateOfBirth)
            throw new InvalidOperationException($"{nameof(AgeRangeAttribute)} only supports date types.");

        var today = DateOnly.FromDateTime(DateTime.Today);
        var latestAllowed = today.AddYears(-MinAge);
        var earliestAllowed = today.AddYears(-(MaxAge + 1)).AddDays(1);

        return dateOfBirth > latestAllowed || dateOfBirth < earliestAllowed
            ? new ValidationResult(FormatErrorMessage(context.DisplayName))
            : ValidationResult.Success;
    }
}
