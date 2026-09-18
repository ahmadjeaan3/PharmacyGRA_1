using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyProjectGRA.Application.Abstractions.SupplyChain;
using PharmacyProjectGRA.Application.DTOs.SupplyChain;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Api.Controllers;

[ApiController]
[Route("api/supply-chain")]
[Authorize]
public sealed class SupplyChainController(ISupplyChainService service) : ControllerBase
{
    [HttpGet("admin/overview"), Authorize(Roles = ApplicationRoles.Admin)]
    public Task<IActionResult> AdminOverview(CancellationToken ct) =>
        Run(() => service.GetAdminOversightAsync(ct));

    [HttpGet("warehouse/dashboard"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> Dashboard(CancellationToken ct) => Run(() => service.GetWarehouseDashboardAsync(UserId(), ct));

    [HttpGet("warehouse/batches"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> Batches([FromQuery] string? query, CancellationToken ct) => Run(() => service.GetWarehouseBatchesAsync(UserId(), query, ct));

    [HttpGet("admin/batches"), Authorize(Roles = ApplicationRoles.Admin)]
    public Task<IActionResult> AdminBatches([FromQuery] string? query, CancellationToken ct) =>
        Run(() => service.GetAdminBatchesAsync(query, ct));

    [HttpPost("warehouse/batches"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> AddBatch([FromBody] UpsertMedicineBatchRequest request, CancellationToken ct) => Run(() => service.UpsertBatchAsync(UserId(), null, request, ct));

    [HttpPut("warehouse/batches/{id:guid}"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> UpdateBatch(Guid id, [FromBody] UpsertMedicineBatchRequest request, CancellationToken ct) => Run(() => service.UpsertBatchAsync(UserId(), id, request, ct));

    [HttpGet("marketplace"), Authorize(Roles = ApplicationRoles.Pharmacy)]
    public Task<IActionResult> Marketplace([FromQuery] string? query, CancellationToken ct) => Run(() => service.GetMarketplaceAsync(UserId(), query, ct));

    [HttpGet("marketplace/{warehouseId:guid}/catalog"), Authorize(Roles = ApplicationRoles.Pharmacy)]
    public Task<IActionResult> Catalog(Guid warehouseId, [FromQuery] string? query, CancellationToken ct) => Run(() => service.GetWarehouseCatalogAsync(warehouseId, query, ct));

    [HttpPost("orders"), Authorize(Roles = ApplicationRoles.Pharmacy)]
    public Task<IActionResult> CreateOrder([FromBody] CreateSupplyOrderRequest request, CancellationToken ct) => Run(() => service.CreateOrderAsync(UserId(), request, ct));

    [HttpGet("orders"), Authorize(Roles = $"{ApplicationRoles.Pharmacy},{ApplicationRoles.Warehouse},{ApplicationRoles.Representative}")]
    public Task<IActionResult> Orders(CancellationToken ct) => Run(() => service.GetMyOrdersAsync(UserId(), Role(), ct));

    [HttpPut("warehouse/orders/{id:guid}/status"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> OrderStatus(Guid id, [FromBody] UpdateSupplyOrderStatusRequest request, CancellationToken ct) => Run(() => service.UpdateOrderStatusAsync(UserId(), id, request, ct));

    [HttpPost("warehouse/orders/{id:guid}/shipment"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> AssignShipment(Guid id, [FromBody] AssignShipmentRequest request, CancellationToken ct) => Run(() => service.AssignShipmentAsync(UserId(), id, request, ct));

    [HttpGet("warehouse/representatives"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> Representatives(CancellationToken ct) => Run(() => service.GetRepresentativesAsync(UserId(), ct));

    [HttpGet("admin/representatives"), Authorize(Roles = ApplicationRoles.Admin)]
    public Task<IActionResult> AdminRepresentatives([FromQuery] string? query, CancellationToken ct) =>
        Run(() => service.GetAdminRepresentativesAsync(query, ct));

    [HttpPost("warehouse/representatives"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> CreateRepresentative([FromBody] CreateRepresentativeRequest request, CancellationToken ct) => Run(() => service.CreateRepresentativeAsync(UserId(), request, ct));

    [HttpPut("warehouse/representatives/{id:guid}"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> UpdateRepresentative(Guid id, [FromBody] UpdateRepresentativeRequest request, CancellationToken ct) =>
        Run(() => service.UpdateRepresentativeAsync(UserId(), id, request, ct));

    [HttpGet("invoices"), Authorize(Roles = $"{ApplicationRoles.Pharmacy},{ApplicationRoles.Warehouse}")]
    public Task<IActionResult> Invoices([FromQuery] string? status, CancellationToken ct) =>
        Run(() => service.GetInvoicesAsync(UserId(), Role(), status, ct));

    [HttpGet("invoices/{id:guid}"), Authorize(Roles = $"{ApplicationRoles.Pharmacy},{ApplicationRoles.Warehouse}")]
    public Task<IActionResult> Invoice(Guid id, CancellationToken ct) =>
        Run(() => service.GetInvoiceAsync(UserId(), Role(), id, ct));

    [HttpPut("warehouse/invoices/{id:guid}"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> UpdateInvoice(Guid id, [FromBody] UpdateSupplyInvoiceRequest request, CancellationToken ct) =>
        Run(() => service.UpdateInvoiceAsync(UserId(), id, request, ct));

    [HttpPost("invoices/{id:guid}/payments"), Authorize(Roles = $"{ApplicationRoles.Pharmacy},{ApplicationRoles.Warehouse}")]
    public Task<IActionResult> RecordPayment(Guid id, [FromBody] RecordSupplyPaymentRequest request, CancellationToken ct) =>
        Run(() => service.RecordPaymentAsync(UserId(), Role(), id, request, ct));

    [HttpPut("representative/shipments/{id:guid}/status"), Authorize(Roles = ApplicationRoles.Representative)]
    public Task<IActionResult> ShipmentStatus(Guid id, [FromBody] UpdateShipmentStatusRequest request, CancellationToken ct) => Run(() => service.UpdateShipmentStatusAsync(UserId(), id, request, ct));

    [HttpGet("representative/shipments/{id:guid}/route"), Authorize(Roles = ApplicationRoles.Representative)]
    public Task<IActionResult> RepresentativeRoute(Guid id, [FromQuery] RepresentativeRouteRequest request, CancellationToken ct) =>
        Run(() => service.GetRepresentativeRouteAsync(UserId(), id, request, ct));

    [HttpPost("pharmacy/shipments/{id:guid}/confirm"), Authorize(Roles = ApplicationRoles.Pharmacy)]
    public Task<IActionResult> Confirm(Guid id, [FromBody] ConfirmDeliveryRequest request, CancellationToken ct) => Run(() => service.ConfirmDeliveryAsync(UserId(), id, request, ct));

    [HttpPost("pharmacy/orders/{id:guid}/returns"), Authorize(Roles = ApplicationRoles.Pharmacy)]
    public Task<IActionResult> CreateReturn(Guid id, [FromBody] CreateSupplyReturnRequest request, CancellationToken ct) => Run(() => service.CreateReturnAsync(UserId(), id, request, ct));

    [HttpGet("returns"), Authorize(Roles = $"{ApplicationRoles.Pharmacy},{ApplicationRoles.Warehouse}")]
    public Task<IActionResult> Returns(CancellationToken ct) => Run(() => service.GetReturnsAsync(UserId(), Role(), ct));

    [HttpPut("warehouse/returns/{id:guid}"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> ReviewReturn(Guid id, [FromBody] ReviewSupplyReturnRequest request, CancellationToken ct) => Run(() => service.ReviewReturnAsync(UserId(), id, request, ct));

    [HttpPost("warehouse/recalls"), Authorize(Roles = ApplicationRoles.Warehouse)]
    public Task<IActionResult> Recall([FromBody] CreateMedicineRecallRequest request, CancellationToken ct) => Run(() => service.CreateRecallAsync(UserId(), request, ct));

    [HttpGet("recalls"), Authorize(Roles = $"{ApplicationRoles.Pharmacy},{ApplicationRoles.Warehouse},{ApplicationRoles.Admin}")]
    public Task<IActionResult> Recalls(CancellationToken ct) => Run(() => service.GetRecallsAsync(UserId(), Role(), ct));

    [HttpGet("pharmacy/restock-suggestions"), Authorize(Roles = ApplicationRoles.Pharmacy)]
    public Task<IActionResult> Suggestions(CancellationToken ct) => Run(() => service.GetRestockSuggestionsAsync(UserId(), ct));

    private Guid UserId() => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : throw new UnauthorizedAccessException("Authenticated user identifier is missing.");
    private string Role()
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(x => x.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var role = new[]
        {
            ApplicationRoles.Admin,
            ApplicationRoles.Warehouse,
            ApplicationRoles.Representative,
            ApplicationRoles.Pharmacy
        }.FirstOrDefault(roles.Contains);
        return role ?? throw new UnauthorizedAccessException("Role is missing.");
    }

    private async Task<IActionResult> Run<T>(Func<Task<T>> action)
    {
        try { return Ok(await action()); }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
        catch (UnauthorizedAccessException ex) { return Forbid(ex.Message); }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
        catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException)
        {
            return Conflict(new
            {
                error = "تغيّرت البيانات أثناء تنفيذ العملية. تم رفض النسخة القديمة لحماية الطلب؛ حدّث القائمة ثم أعد المحاولة."
            });
        }
    }
}
