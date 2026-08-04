using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PharmacyProjectGRA.Application.Abstractions.Authentication;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Options;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed class PasswordResetDeliveryService(
    IOptions<PasswordResetOptions> options,
    IHostEnvironment environment,
    ILogger<PasswordResetDeliveryService> logger) : IPasswordResetDeliveryService
{
    private readonly PasswordResetOptions _options = options.Value;

    public async Task<string?> SendAsync(
        AppUser user,
        string encodedToken,
        CancellationToken cancellationToken = default)
    {
        if (_options.SmtpEnabled)
        {
            await SendEmailAsync(user, encodedToken, cancellationToken);
            return null;
        }

        if (environment.IsDevelopment() && _options.ExposeTokenInDevelopment)
        {
            logger.LogInformation(
                "A development password reset token was generated for {Email}.",
                user.Email);
            return encodedToken;
        }

        logger.LogError(
            "Password reset was requested for {Email}, but SMTP delivery is not configured.",
            user.Email);
        return null;
    }

    private async Task SendEmailAsync(
        AppUser user,
        string encodedToken,
        CancellationToken cancellationToken)
    {
        using var message = new MailMessage
        {
            From = new MailAddress(_options.FromEmail, _options.FromName),
            Subject = "رمز استعادة كلمة المرور - دوائي",
            Body = $"""
                مرحبًا {user.FullName}،

                استخدم الرمز التالي داخل تطبيق دوائي لإعادة تعيين كلمة المرور:

                {encodedToken}

                تنتهي صلاحية الرمز بعد 15 دقيقة. إذا لم تطلب الاستعادة فتجاهل هذه الرسالة.
                """,
            IsBodyHtml = false
        };
        message.To.Add(new MailAddress(user.Email!));

        using var client = new SmtpClient(_options.SmtpHost, _options.SmtpPort)
        {
            EnableSsl = _options.EnableSsl,
            Credentials = string.IsNullOrWhiteSpace(_options.Username)
                ? CredentialCache.DefaultNetworkCredentials
                : new NetworkCredential(_options.Username, _options.Password)
        };
        await client.SendMailAsync(message, cancellationToken);
    }
}
