using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Account;
using PharmacyProjectGRA.Application.DTOs.Account;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class AccountService(UserManager<AppUser> userManager) : IAccountService
{
    public async Task<AccountProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId, cancellationToken);
        return await MapAsync(user);
    }

    public async Task<AccountProfileDto> UpdateProfileAsync(Guid userId, UpdateAccountProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId, cancellationToken);
        user.FullName = request.FullName.Trim();
        var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        if (!string.Equals(user.PhoneNumber, phoneNumber, StringComparison.Ordinal))
        {
            user.PhoneNumber = phoneNumber;
            user.PhoneNumberConfirmed = false;
        }

        var result = await userManager.UpdateAsync(user);
        EnsureSucceeded(result);
        return await MapAsync(user);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId, cancellationToken);
        var result = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        EnsureSucceeded(result);
    }

    public async Task<AccountProfileDto> UpdateProfileImageAsync(
        Guid userId,
        byte[] imageData,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId, cancellationToken);
        user.ProfileImageData = imageData;
        user.ProfileImageContentType = contentType;
        user.ProfileImageUpdatedAtUtc = DateTime.UtcNow;
        EnsureSucceeded(await userManager.UpdateAsync(user));
        return await MapAsync(user);
    }

    public async Task<AccountProfileDto> DeleteProfileImageAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(userId, cancellationToken);
        user.ProfileImageData = null;
        user.ProfileImageContentType = null;
        user.ProfileImageUpdatedAtUtc = DateTime.UtcNow;
        EnsureSucceeded(await userManager.UpdateAsync(user));
        return await MapAsync(user);
    }

    public async Task<(byte[] Data, string ContentType)?> GetProfileImageAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var image = await userManager.Users
            .AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => new { x.ProfileImageData, x.ProfileImageContentType })
            .FirstOrDefaultAsync(cancellationToken);

        return image?.ProfileImageData is { Length: > 0 }
            ? (image.ProfileImageData, image.ProfileImageContentType ?? "image/jpeg")
            : null;
    }

    private async Task<AppUser> GetUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await userManager.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
        ?? throw new KeyNotFoundException("Account was not found.");

    private async Task<AccountProfileDto> MapAsync(AppUser user) => new()
    {
        UserId = user.Id,
        FullName = user.FullName,
        Email = user.Email ?? string.Empty,
        PhoneNumber = user.PhoneNumber,
        Roles = (await userManager.GetRolesAsync(user)).ToList(),
        IsActive = user.IsActive,
        CreatedAtUtc = user.CreatedAtUtc,
        HasProfileImage = user.ProfileImageData is { Length: > 0 },
        ProfileImageUpdatedAtUtc = user.ProfileImageUpdatedAtUtc
    };

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            var messages = result.Errors.Select(error => error.Code switch
            {
                "PasswordMismatch" => "كلمة المرور الحالية غير صحيحة.",
                "PasswordTooShort" => "كلمة المرور الجديدة أقصر من الحد المطلوب.",
                "PasswordRequiresDigit" => "يجب أن تحتوي كلمة المرور على رقم واحد على الأقل.",
                "PasswordRequiresUpper" => "يجب أن تحتوي كلمة المرور على حرف إنكليزي كبير واحد على الأقل.",
                "PasswordRequiresLower" => "يجب أن تحتوي كلمة المرور على حرف إنكليزي صغير واحد على الأقل.",
                "PasswordRequiresNonAlphanumeric" => "يجب أن تحتوي كلمة المرور على رمز خاص واحد على الأقل.",
                _ => "تعذر حفظ التغيير. تحقق من البيانات وحاول مرة أخرى."
            });
            throw new InvalidOperationException(string.Join(" ", messages.Distinct()));
        }
    }
}
