using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Persistence;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        await context.Database.MigrateAsync(cancellationToken);

        foreach (var role in ApplicationRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(role));
            }
        }

        var adminEmail = configuration["SeedData:AdminEmail"] ?? "admin@pharmacy.local";
        var adminPassword = configuration["SeedData:AdminPassword"] ?? "Admin@12345";
        var adminFullName = configuration["SeedData:AdminFullName"] ?? "System Administrator";

        var adminUser = await userManager.Users.FirstOrDefaultAsync(x => x.Email == adminEmail, cancellationToken);
        if (adminUser is not null)
        {
            return;
        }

        adminUser = new AppUser
        {
            Id = Guid.NewGuid(),
            FullName = adminFullName,
            Email = adminEmail,
            UserName = adminEmail,
            PhoneNumber = "0000000000",
            EmailConfirmed = true,
            PhoneNumberConfirmed = true,
            IsActive = true
        };

        var result = await userManager.CreateAsync(adminUser, adminPassword);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(x => x.Description));
            throw new InvalidOperationException($"Failed to seed admin user: {errors}");
        }

        await userManager.AddToRoleAsync(adminUser, ApplicationRoles.Admin);
    }
}
