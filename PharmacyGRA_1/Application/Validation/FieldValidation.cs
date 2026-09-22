using System.Text.RegularExpressions;

namespace PharmacyProjectGRA.Application.Validation;

public static partial class FieldValidation
{
    public static bool IsValidPersonName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && PersonNameRegex().IsMatch(value.Trim());

    public static bool IsValidSyrianPhoneNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = Regex.Replace(value.Trim(), @"[\s()\-]", string.Empty);
        return SyrianPhoneRegex().IsMatch(normalized);
    }

    [GeneratedRegex(@"^[\p{L}\p{M}][\p{L}\p{M}\s.'’\-]*$", RegexOptions.CultureInvariant)]
    private static partial Regex PersonNameRegex();

    // Syrian mobile/landline, local or international: 09xxxxxxxx, 011xxxxxxx, +9639xxxxxxxx.
    [GeneratedRegex(@"^(?:09\d{8}|0[1-8]\d{7,8}|\+9639\d{8}|\+963[1-8]\d{7,8}|009639\d{8}|00963[1-8]\d{7,8})$", RegexOptions.CultureInvariant)]
    private static partial Regex SyrianPhoneRegex();
}
