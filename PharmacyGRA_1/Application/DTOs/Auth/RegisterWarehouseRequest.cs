namespace PharmacyProjectGRA.Application.DTOs.Auth;

public sealed record RegisterWarehouseRequest(
    string FullName,
    string Email,
    string Password,
    string? PhoneNumber,
    string WarehouseName,
    string LicenseNumber,
    string City,
    string Area,
    string Address,
    string? Description,
    double? Latitude,
    double? Longitude,
    decimal MinimumOrderAmount,
    decimal DeliveryFee);
