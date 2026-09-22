using PharmacyProjectGRA.Application.Validation;

namespace PharmacyProjectGRA.Tests;

public sealed class FieldValidationTests
{
    [Theory]
    [InlineData("0912345678")]
    [InlineData("+963912345678")]
    [InlineData("00963912345678")]
    [InlineData("0111234567")]
    [InlineData("09 123 456 78")]
    public void Syrian_phone_accepts_supported_realistic_formats(string value) =>
        Assert.True(FieldValidation.IsValidSyrianPhoneNumber(value));

    [Theory]
    [InlineData("091234567")]
    [InlineData("12345")]
    [InlineData("09abcdefgh")]
    [InlineData("+12025550123")]
    [InlineData("")]
    public void Syrian_phone_rejects_invalid_or_non_syrian_values(string value) =>
        Assert.False(FieldValidation.IsValidSyrianPhoneNumber(value));

    [Theory]
    [InlineData("عمران الأنطاكي")]
    [InlineData("Ahmad Al-Ali")]
    [InlineData("D'Angelo")]
    public void Person_name_accepts_letters_and_normal_separators(string value) =>
        Assert.True(FieldValidation.IsValidPersonName(value));

    [Theory]
    [InlineData("Omran123")]
    [InlineData("@admin")]
    [InlineData("")]
    public void Person_name_rejects_digits_symbols_and_empty_values(string value) =>
        Assert.False(FieldValidation.IsValidPersonName(value));
}
