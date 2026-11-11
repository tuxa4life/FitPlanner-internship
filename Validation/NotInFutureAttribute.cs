using System.ComponentModel.DataAnnotations;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class NotInFutureAttribute : ValidationAttribute
{
    public NotInFutureAttribute() : base("{0} cannot be in the future.") { }

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is null) return ValidationResult.Success;
        bool isFuture = value switch
        {
            DateOnly d => d > DateOnly.FromDateTime(DateTime.Today),
            _ => throw new InvalidOperationException($"{nameof(NotInFutureAttribute)} only supports date types.")
        };

        return isFuture ? new ValidationResult(FormatErrorMessage(context.DisplayName)) : ValidationResult.Success;
    }
}