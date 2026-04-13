using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Authentication;
using PharmacyProjectGRA.Application.DTOs.Auth;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Authentication;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Services;

public class AuthService(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    PharmacyDbContext context,
    IJwtTokenGenerator jwtTokenGenerator) : IAuthService
{
    public async Task<AuthResponse> BootstrapAdminAsync(BootstrapAdminRequest request, CancellationToken cancellationToken = default)
    {
        var admins = await userManager.GetUsersInRoleAsync(ApplicationRoles.Admin);
        if (admins.Count > 0)
        {
            throw new InvalidOperationException("An admin account already exists. Bootstrap can only be used once.");
        }

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName,
            Email = request.Email.Trim(),
            UserName = request.Email.Trim(),
            PhoneNumber = request.PhoneNumber,
            EmailConfirmed = true,
            PhoneNumberConfirmed = !string.IsNullOrWhiteSpace(request.PhoneNumber),
            IsActive = true
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            throw CreateValidationException(result);
        }

        await userManager.AddToRoleAsync(user, ApplicationRoles.Admin);
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return await jwtTokenGenerator.GenerateAsync(user, roles, null, cancellationToken);
    }

    public async Task<AuthResponse> RegisterUserAsync(RegisterUserRequest request, CancellationToken cancellationToken = default)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName,
            Email = request.Email.Trim(),
            UserName = request.Email.Trim(),
            PhoneNumber = request.PhoneNumber,
            EmailConfirmed = true,
            PhoneNumberConfirmed = !string.IsNullOrWhiteSpace(request.PhoneNumber)
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            throw CreateValidationException(result);
        }

        await userManager.AddToRoleAsync(user, ApplicationRoles.User);
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return await jwtTokenGenerator.GenerateAsync(user, roles, null, cancellationToken);
    }

    public async Task<AuthResponse> RegisterPharmacyAsync(RegisterPharmacyRequest request, CancellationToken cancellationToken = default)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName,
            Email = request.Email.Trim(),
            UserName = request.Email.Trim(),
            PhoneNumber = request.PhoneNumber,
            EmailConfirmed = true,
            PhoneNumberConfirmed = true
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            throw CreateValidationException(result);
        }

        await userManager.AddToRoleAsync(user, ApplicationRoles.Pharmacy);

        var pharmacyProfile = new PharmacyProfile
        {
            AppUserId = user.Id,
            PharmacyName = request.PharmacyName,
            LicenseNumber = request.LicenseNumber,
            City = request.City,
            Area = request.Area,
            Address = request.Address,
            Description = request.Description,
            IsApproved = false,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            LocationSyncedAtUtc = request.Latitude.HasValue && request.Longitude.HasValue ? DateTime.UtcNow : null,
            TimeZoneId = "Syria Standard Time"
        };

        await context.PharmacyProfiles.AddAsync(pharmacyProfile, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return await jwtTokenGenerator.GenerateAsync(user, roles, pharmacyProfile.Id, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.Users
            .Include(x => x.PharmacyProfile)
            .FirstOrDefaultAsync(x => x.Email == request.Email.Trim(), cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid email or password.");

        var signInResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return await jwtTokenGenerator.GenerateAsync(user, roles, user.PharmacyProfile?.Id, cancellationToken);
    }

    private static InvalidOperationException CreateValidationException(IdentityResult result)
    {
        var errors = string.Join(", ", result.Errors.Select(x => x.Description));
        return new InvalidOperationException(errors);
    }
}
