namespace PharmacyProjectGRA.Application.DTOs.SupplyChain;

public sealed record SupplyDashboardDto(
    int ActiveBatches,
    int LowStockBatches,
    int ExpiringBatches,
    int PendingOrders,
    int ActiveDeliveries,
    decimal InventoryValue,
    IReadOnlyList<SupplyOrderDto> RecentOrders,
    IReadOnlyList<MedicineBatchDto> Alerts);

// Privacy-safe, platform-wide indicators for administrators. This DTO deliberately
// excludes party names, invoice amounts, payment references, return reasons and notes.
public sealed record AdminSupplyOversightDto(
    int ActiveWarehouses,
    int ActivePharmacies,
    int OrdersLast30Days,
    int PendingOrders,
    int ActiveShipments,
    int DeliveredLast30Days,
    int FailedShipmentsLast30Days,
    int UnpaidInvoices,
    int OverdueInvoices,
    int OpenReturns,
    int CompletedReturnsLast30Days,
    int ActiveRecalls,
    int LowStockBatches,
    int ExpiringBatches,
    decimal DeliverySuccessRate,
    decimal ReturnRate);

public sealed record MedicineBatchDto(
    Guid Id,
    Guid MedicineId,
    string MedicineName,
    string BatchNumber,
    int QuantityAvailable,
    int QuantityReserved,
    int SellableQuantity,
    decimal PurchasePrice,
    decimal WholesalePrice,
    DateTime? ProductionDateUtc,
    DateTime ExpiryDateUtc,
    string? StorageLocation,
    bool IsActive,
    string Health);

public sealed record AdminMedicineBatchDto(
    Guid WarehouseId,
    string WarehouseName,
    MedicineBatchDto Batch);

public sealed record UpsertMedicineBatchRequest(
    Guid MedicineId,
    string BatchNumber,
    int QuantityAvailable,
    decimal PurchasePrice,
    decimal WholesalePrice,
    DateTime? ProductionDateUtc,
    DateTime ExpiryDateUtc,
    string? StorageLocation);

public sealed record WarehouseMarketplaceDto(
    Guid Id,
    string Name,
    string City,
    string Area,
    string Address,
    decimal MinimumOrderAmount,
    decimal DeliveryFee,
    int AvailableMedicines,
    double? DistanceKm);

public sealed record WarehouseCatalogItemDto(
    Guid MedicineId,
    string MedicineName,
    string? ScientificName,
    int AvailableQuantity,
    decimal BestPrice,
    DateTime NearestExpiry);

public sealed record CreateSupplyOrderItemRequest(Guid MedicineId, int Quantity);
public sealed record CreateSupplyOrderRequest(
    Guid WarehouseProfileId,
    IReadOnlyList<CreateSupplyOrderItemRequest> Items,
    string? Note);

public sealed record SupplyOrderBatchAllocationDto(
    Guid Id,
    Guid MedicineBatchId,
    string BatchNumber,
    int ReservedQuantity,
    int DeliveredQuantity,
    decimal UnitPrice,
    DateTime ExpiryDateUtc,
    string? StorageLocation);

public sealed record SupplyOrderItemDto(
    Guid Id,
    Guid MedicineId,
    string MedicineName,
    string? BatchNumber,
    int RequestedQuantity,
    int ApprovedQuantity,
    int DeliveredQuantity,
    decimal UnitPrice,
    IReadOnlyList<SupplyOrderBatchAllocationDto> BatchAllocations);

public sealed record ShipmentDto(
    Guid Id,
    string ShipmentCode,
    string Status,
    Guid? RepresentativeProfileId,
    string? RepresentativeName,
    string PickupQrToken,
    DateTime? DispatchedAtUtc,
    DateTime? DeliveredAtUtc,
    IReadOnlyList<TrackingEventDto> Tracking);

public sealed record TrackingEventDto(
    string Status,
    string? Note,
    double? Latitude,
    double? Longitude,
    DateTime OccurredAtUtc);

public sealed record SupplyOrderDto(
    Guid Id,
    string OrderCode,
    string Status,
    string PharmacyName,
    string WarehouseName,
    string? PharmacyPhoneNumber,
    string PharmacyCity,
    string PharmacyArea,
    string PharmacyAddress,
    double? PharmacyLatitude,
    double? PharmacyLongitude,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal TotalAmount,
    DateTime CreatedAtUtc,
    IReadOnlyList<SupplyOrderItemDto> Items,
    ShipmentDto? Shipment,
    SupplyInvoiceDto? Invoice);

public sealed record UpdateSupplyOrderStatusRequest(string Status, string? Note);
public sealed record AssignShipmentRequest(Guid RepresentativeProfileId, int PackageCount);
public sealed record UpdateShipmentStatusRequest(string Status, string? Note, double? Latitude, double? Longitude);
public sealed record RepresentativeRouteRequest(double Latitude, double Longitude);
public sealed record RepresentativeRoutePointDto(double Latitude, double Longitude);
public sealed record RepresentativeRouteDto(
    Guid ShipmentId,
    string ShipmentCode,
    string PharmacyName,
    string PharmacyAddress,
    double OriginLatitude,
    double OriginLongitude,
    double DestinationLatitude,
    double DestinationLongitude,
    bool RouteAvailable,
    double DistanceMeters,
    double? DurationSeconds,
    IReadOnlyList<RepresentativeRoutePointDto> Path);
public sealed record ConfirmDeliveryRequest(
    string QrToken,
    string? ProofNote,
    string PaymentChoice,
    decimal? PaymentAmount,
    string? PaymentMethod);

public sealed record RepresentativeDto(
    Guid Id,
    Guid UserId,
    string FullName,
    string Email,
    string EmployeeCode,
    string? VehiclePlateNumber,
    bool IsEnabled,
    bool AccountIsActive,
    bool IsAvailable,
    bool IsOnShift,
    IReadOnlyList<int> WorkingDays,
    TimeOnly? ShiftStart,
    TimeOnly? ShiftEnd,
    string? AvailabilityNote,
    int ActiveDeliveries,
    int CompletedDeliveries);

public sealed record AdminRepresentativeDto(
    Guid WarehouseId,
    string WarehouseName,
    RepresentativeDto Representative);

public sealed record CreateRepresentativeRequest(
    string FullName,
    string Email,
    string Password,
    string EmployeeCode,
    string? VehiclePlateNumber);

public sealed record UpdateRepresentativeRequest(
    string FullName,
    string EmployeeCode,
    string? VehiclePlateNumber,
    bool IsEnabled,
    bool IsAvailable,
    IReadOnlyList<int> WorkingDays,
    TimeOnly? ShiftStart,
    TimeOnly? ShiftEnd,
    string? AvailabilityNote);

public sealed record SupplyInvoiceDto(
    Guid Id,
    Guid OrderId,
    string InvoiceNumber,
    string OrderCode,
    string PharmacyName,
    string WarehouseName,
    string Status,
    string PaymentStatus,
    string PaymentMethod,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal DiscountAmount,
    decimal TaxAmount,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal RemainingAmount,
    DateTime IssuedAtUtc,
    DateTime DueAtUtc,
    DateTime? PaidAtUtc,
    string? WarehouseNote,
    IReadOnlyList<SupplyPaymentDto> Payments,
    IReadOnlyList<SupplyInvoiceItemDto> Items);

public sealed record SupplyInvoiceItemDto(
    string MedicineName,
    string? BatchNumber,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record SupplyPaymentDto(
    Guid Id,
    decimal Amount,
    string Method,
    string Status,
    string? ReferenceNumber,
    string? Note,
    DateTime PaidAtUtc);

public sealed record UpdateSupplyInvoiceRequest(
    string PaymentMethod,
    DateTime DueAtUtc,
    decimal DiscountAmount,
    decimal TaxAmount,
    string? WarehouseNote);

public sealed record RecordSupplyPaymentRequest(
    decimal Amount,
    string Method,
    string? ReferenceNumber,
    string? Note);

public sealed record CreateSupplyReturnRequest(Guid OrderItemId, int Quantity, string Reason);
public sealed record ReviewSupplyReturnRequest(string Status, string? Note);
public sealed record SupplyReturnDto(
    Guid Id,
    Guid OrderItemId,
    string OrderCode,
    string PharmacyName,
    string WarehouseName,
    string MedicineName,
    int Quantity,
    decimal UnitPrice,
    decimal RefundAmount,
    string Reason,
    string Status,
    string? ReviewNote,
    DateTime CreatedAtUtc);

public sealed record CreateMedicineRecallRequest(Guid MedicineBatchId, string Reason, string Severity);
public sealed record MedicineRecallDto(
    Guid Id,
    Guid BatchId,
    string BatchNumber,
    string MedicineName,
    string Reason,
    string Severity,
    string Status,
    DateTime InitiatedAtUtc);

public sealed record RestockSuggestionDto(
    Guid MedicineId,
    string MedicineName,
    int CurrentQuantity,
    int LowStockThreshold,
    int SuggestedQuantity,
    Guid? RecommendedWarehouseId,
    string? RecommendedWarehouseName,
    decimal? BestPrice);
