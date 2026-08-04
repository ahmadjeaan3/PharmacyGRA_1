using System.Globalization;
using System.Text;

namespace PharmacyProjectGRA.Domain.Common;

public static class MedicineNameNormalizer
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var previousWasSpace = false;

        foreach (var rawCharacter in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(rawCharacter) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var character = rawCharacter switch
            {
                'أ' or 'إ' or 'آ' or 'ٱ' => 'ا',
                'ى' or 'ئ' => 'ي',
                'ة' => 'ه',
                'ؤ' => 'و',
                'پ' => 'ب',
                'چ' => 'ج',
                'ژ' => 'ز',
                'گ' => 'ك',
                'ـ' => '\0',
                _ => char.ToLowerInvariant(rawCharacter)
            };

            if (character == '\0')
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                previousWasSpace = false;
            }
            else if (!previousWasSpace && builder.Length > 0)
            {
                builder.Append(' ');
                previousWasSpace = true;
            }
        }

        return builder.ToString().Trim();
    }
}

