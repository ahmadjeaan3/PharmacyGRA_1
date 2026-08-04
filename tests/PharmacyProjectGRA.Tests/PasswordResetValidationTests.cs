using PharmacyProjectGRA.Application.DTOs.Auth;
using PharmacyProjectGRA.Application.Validators.Auth;

namespace PharmacyProjectGRA.Tests;

public sealed class PasswordResetValidationTests
{
    [Theory]
    [InlineData("user@example.com", true)]
    [InlineData("not-an-email", false)]
    [InlineData("", false)]
    public void ForgotPasswordValidator_ValidatesEmail(string email, bool expected)
    {
        var result = new ForgotPasswordRequestValidator().Validate(
            new ForgotPasswordRequest { Email = email });

        Assert.Equal(expected, result.IsValid);
    }

    [Fact]
    public void ResetPasswordValidator_AcceptsStrongMatchingPassword()
    {
        var request = new ResetPasswordRequest
        {
            Email = "user@example.com",
            Token = "valid-token",
            NewPassword = "StrongPass1!",
            ConfirmNewPassword = "StrongPass1!"
        };

        var result = new ResetPasswordRequestValidator().Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("weak", "weak")]
    [InlineData("StrongPass1!", "DifferentPass1!")]
    public void ResetPasswordValidator_RejectsWeakOrMismatchedPassword(
        string password,
        string confirmation)
    {
        var request = new ResetPasswordRequest
        {
            Email = "user@example.com",
            Token = "valid-token",
            NewPassword = password,
            ConfirmNewPassword = confirmation
        };

        var result = new ResetPasswordRequestValidator().Validate(request);

        Assert.False(result.IsValid);
    }
}
