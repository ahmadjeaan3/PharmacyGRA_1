using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PharmacyProjectGRA.Application.DTOs.Auth;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Authentication;

public class JwtTokenGenerator(IOptions<JwtOptions> options) : IJwtTokenGenerator
{
    private readonly JwtOptions _jwtOptions = options.Value;

    public Task<AuthResponse> GenerateAsync(
        AppUser user,
        IReadOnlyList<string> roles,
        Guid? pharmacyProfileId,
        Guid? organizationProfileId,
        CancellationToken cancellationToken = default)
    {
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(_jwtOptions.ExpiryInMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.UniqueName, user.UserName ?? user.Email ?? string.Empty),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName)
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        if (pharmacyProfileId.HasValue)
        {
            claims.Add(new Claim("pharmacyProfileId", pharmacyProfileId.Value.ToString()));
        }

        if (organizationProfileId.HasValue)
        {
            claims.Add(new Claim("organizationProfileId", organizationProfileId.Value.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return Task.FromResult(new AuthResponse
        {
            AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAtUtc = expiresAtUtc,
            User = new UserSummary
            {
                UserId = user.Id,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                Roles = roles,
                PharmacyProfileId = pharmacyProfileId,
                OrganizationProfileId = organizationProfileId,
                HasProfileImage = user.ProfileImageData is { Length: > 0 },
                ProfileImageUpdatedAtUtc = user.ProfileImageUpdatedAtUtc
            }
        });
    }
}
