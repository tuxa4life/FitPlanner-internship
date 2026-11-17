using System.ComponentModel.DataAnnotations;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class MaxDecimalPlacesAttribute : ValidationAttribute
{
    public int Places { get; }

    public MaxDecimalPlacesAttribute(int places) : base("{0} cannot have more than {1} decimal places.")
    {
        Places = places;
    }

    public override string FormatErrorMessage(string name) => string.Format(ErrorMessageString, name, Places);

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is null) return ValidationResult.Success;
        if (value is not decimal d)
            throw new InvalidOperationException($"{nameof(MaxDecimalPlacesAttribute)} only supports decimal types.");

        return Math.Round(d, Places) == d
            ? ValidationResult.Success
            : new ValidationResult(FormatErrorMessage(context.DisplayName));
    }
}
