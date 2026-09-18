using PharmacyProjectGRA.Application.DTOs.SupplyChain;

namespace PharmacyProjectGRA.Application.Abstractions.SupplyChain;

public interface ISupplyChainService
{
    Task<AdminSupplyOversightDto> GetAdminOversightAsync(CancellationToken ct);
    Task<SupplyDashboardDto> GetWarehouseDashboardAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlyList<MedicineBatchDto>> GetWarehouseBatchesAsync(Guid userId, string? query, CancellationToken ct);
    Task<IReadOnlyList<AdminMedicineBatchDto>> GetAdminBatchesAsync(string? query, CancellationToken ct);
    Task<MedicineBatchDto> UpsertBatchAsync(Guid userId, Guid? batchId, UpsertMedicineBatchRequest request, CancellationToken ct);
    Task<IReadOnlyList<WarehouseMarketplaceDto>> GetMarketplaceAsync(Guid pharmacyUserId, string? query, CancellationToken ct);
    Task<IReadOnlyList<WarehouseCatalogItemDto>> GetWarehouseCatalogAsync(Guid warehouseId, string? query, CancellationToken ct);
    Task<SupplyOrderDto> CreateOrderAsync(Guid pharmacyUserId, CreateSupplyOrderRequest request, CancellationToken ct);
    Task<IReadOnlyList<SupplyOrderDto>> GetMyOrdersAsync(Guid userId, string role, CancellationToken ct);
    Task<SupplyOrderDto> UpdateOrderStatusAsync(Guid warehouseUserId, Guid orderId, UpdateSupplyOrderStatusRequest request, CancellationToken ct);
    Task<SupplyOrderDto> AssignShipmentAsync(Guid warehouseUserId, Guid orderId, AssignShipmentRequest request, CancellationToken ct);
    Task<IReadOnlyList<RepresentativeDto>> GetRepresentativesAsync(Guid warehouseUserId, CancellationToken ct);
    Task<IReadOnlyList<AdminRepresentativeDto>> GetAdminRepresentativesAsync(string? query, CancellationToken ct);
    Task<RepresentativeDto> CreateRepresentativeAsync(Guid warehouseUserId, CreateRepresentativeRequest request, CancellationToken ct);
    Task<RepresentativeDto> UpdateRepresentativeAsync(Guid warehouseUserId, Guid representativeId, UpdateRepresentativeRequest request, CancellationToken ct);
    Task<IReadOnlyList<SupplyInvoiceDto>> GetInvoicesAsync(Guid userId, string role, string? status, CancellationToken ct);
    Task<SupplyInvoiceDto> GetInvoiceAsync(Guid userId, string role, Guid invoiceId, CancellationToken ct);
    Task<SupplyInvoiceDto> UpdateInvoiceAsync(Guid warehouseUserId, Guid invoiceId, UpdateSupplyInvoiceRequest request, CancellationToken ct);
    Task<SupplyInvoiceDto> RecordPaymentAsync(Guid userId, string role, Guid invoiceId, RecordSupplyPaymentRequest request, CancellationToken ct);
    Task<SupplyOrderDto> UpdateShipmentStatusAsync(Guid representativeUserId, Guid shipmentId, UpdateShipmentStatusRequest request, CancellationToken ct);
    Task<RepresentativeRouteDto> GetRepresentativeRouteAsync(Guid representativeUserId, Guid shipmentId, RepresentativeRouteRequest request, CancellationToken ct);
    Task<SupplyOrderDto> ConfirmDeliveryAsync(Guid pharmacyUserId, Guid shipmentId, ConfirmDeliveryRequest request, CancellationToken ct);
    Task<SupplyReturnDto> CreateReturnAsync(Guid pharmacyUserId, Guid orderId, CreateSupplyReturnRequest request, CancellationToken ct);
    Task<IReadOnlyList<SupplyReturnDto>> GetReturnsAsync(Guid userId, string role, CancellationToken ct);
    Task<SupplyReturnDto> ReviewReturnAsync(Guid warehouseUserId, Guid returnId, ReviewSupplyReturnRequest request, CancellationToken ct);
    Task<MedicineRecallDto> CreateRecallAsync(Guid warehouseUserId, CreateMedicineRecallRequest request, CancellationToken ct);
    Task<IReadOnlyList<MedicineRecallDto>> GetRecallsAsync(Guid userId, string role, CancellationToken ct);
    Task<IReadOnlyList<RestockSuggestionDto>> GetRestockSuggestionsAsync(Guid pharmacyUserId, CancellationToken ct);
}
