using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public partial class ValidateEmailAttribute : ValidationAttribute
{
    private static readonly HashSet<string> AllowedDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        "gmail.com", "googlemail.com",
        "outlook.com", "hotmail.com", "live.com", "msn.com",
        "hotmail.co.uk", "hotmail.fr", "hotmail.de", "hotmail.it", "outlook.fr", "outlook.de",
        "yahoo.com", "ymail.com", "yahoo.co.uk", "yahoo.fr", "yahoo.de", "aol.com",
        "icloud.com", "me.com", "mac.com",
        "protonmail.com", "proton.me", "pm.me", "tutanota.com", "tuta.io",
        "mail.ru", "inbox.ru", "list.ru", "bk.ru", "internet.ru",
        "yandex.ru", "yandex.com", "ya.ru", "rambler.ru",
        "gmx.com", "gmx.net", "gmx.de", "web.de", "mail.com", "zoho.com",
    };

    public ValidateEmailAttribute() : base("{0} must be a valid address from a supported email provider (e.g. gmail.com, outlook.com, mail.ru).") { }

    protected override ValidationResult? IsValid(object? value, ValidationContext context)
    {
        if (value is null) return ValidationResult.Success;
        if (value is not string email)
        {
            throw new InvalidOperationException($"{nameof(ValidateEmailAttribute)} only supports string values.");
        }

        return IsValidEmail(email) ? ValidationResult.Success : new ValidationResult(FormatErrorMessage(context.DisplayName));
    }

    public static bool IsValidEmail(string email)
    {
        var atIndex = email.LastIndexOf('@');
        if (atIndex <= 0 || atIndex != email.IndexOf('@')) return false;

        var localPart = email[..atIndex];
        var domain = email[(atIndex + 1)..];

        return localPart.Length <= 64 && LocalPartRegex().IsMatch(localPart) && AllowedDomains.Contains(domain);
    }

    [GeneratedRegex(@"^[A-Za-z0-9_%+-]+(\.[A-Za-z0-9_%+-]+)*$")]
    private static partial Regex LocalPartRegex();
}
