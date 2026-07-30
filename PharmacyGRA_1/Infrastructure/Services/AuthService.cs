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
        return await jwtTokenGenerator.GenerateAsync(user, roles, null, null, cancellationToken);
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
            PhoneNumberConfirmed = !string.IsNullOrWhiteSpace(request.PhoneNumber)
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
            HasDeliveryService = request.HasDeliveryService,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            LocationSyncedAtUtc = request.Latitude.HasValue && request.Longitude.HasValue ? DateTime.UtcNow : null,
            LocationSource = request.Latitude.HasValue && request.Longitude.HasValue
                ? PharmacyLocationSources.Registration
                : PharmacyLocationSources.Unknown,
            LocationAccuracyMeters = null,
            IsLocationVerified = false,
            LocationVerifiedAtUtc = null,
            TimeZoneId = "Syria Standard Time"
        };

        await context.PharmacyProfiles.AddAsync(pharmacyProfile, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return await jwtTokenGenerator.GenerateAsync(user, roles, pharmacyProfile.Id, null, cancellationToken);
    }

    public async Task<AuthResponse> RegisterOrganizationAsync(RegisterOrganizationRequest request, CancellationToken cancellationToken = default)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName,
            Email = request.Email.Trim(),
            UserName = request.Email.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            EmailConfirmed = true,
            PhoneNumberConfirmed = !string.IsNullOrWhiteSpace(request.PhoneNumber)
        };

        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            throw CreateValidationException(result);
        }

        await userManager.AddToRoleAsync(user, ApplicationRoles.Organization);

        var organizationProfile = new OrganizationProfile
        {
            AppUserId = user.Id,
            OrganizationName = request.OrganizationName.Trim(),
            RegistrationNumber = request.RegistrationNumber.Trim(),
            City = request.City.Trim(),
            Area = request.Area.Trim(),
            Address = request.Address.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsApproved = false
        };

        await context.OrganizationProfiles.AddAsync(organizationProfile, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return await jwtTokenGenerator.GenerateAsync(user, roles, null, organizationProfile.Id, cancellationToken);
    }

    public async Task<AuthResponse> RegisterWarehouseAsync(RegisterWarehouseRequest request, CancellationToken cancellationToken = default)
    {
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            FullName = request.FullName.Trim(),
            Email = request.Email.Trim(),
            UserName = request.Email.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            EmailConfirmed = true,
            PhoneNumberConfirmed = !string.IsNullOrWhiteSpace(request.PhoneNumber)
        };
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded) throw CreateValidationException(result);
        await userManager.AddToRoleAsync(user, ApplicationRoles.Warehouse);
        var profile = new WarehouseProfile
        {
            AppUserId = user.Id,
            WarehouseName = request.WarehouseName.Trim(),
            LicenseNumber = request.LicenseNumber.Trim(),
            City = request.City.Trim(),
            Area = request.Area.Trim(),
            Address = request.Address.Trim(),
            Description = request.Description?.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            MinimumOrderAmount = request.MinimumOrderAmount,
            DeliveryFee = request.DeliveryFee,
            IsApproved = false
        };
        context.WarehouseProfiles.Add(profile);
        await context.SaveChangesAsync(cancellationToken);
        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return await jwtTokenGenerator.GenerateAsync(user, roles, null, null, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.Users
            .Include(x => x.PharmacyProfile)
            .Include(x => x.OrganizationProfile)
            .Include(x => x.WarehouseProfile)
            .FirstOrDefaultAsync(x => x.Email == request.Email.Trim(), cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid email or password.");

        if (!user.IsActive)
        {
            throw new UnauthorizedAccessException("This account has been suspended by platform administration.");
        }

        var signInResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
        {
            throw new UnauthorizedAccessException("Invalid email or password.");
        }

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        return await jwtTokenGenerator.GenerateAsync(
            user,
            roles,
            user.PharmacyProfile?.Id,
            user.OrganizationProfile?.Id,
            cancellationToken);
    }

    private static InvalidOperationException CreateValidationException(IdentityResult result)
    {
        var errors = string.Join(", ", result.Errors.Select(x => x.Description));
        return new InvalidOperationException(errors);
    }
}
