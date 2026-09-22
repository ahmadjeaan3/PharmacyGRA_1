using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Application.Abstractions.Notifications;
using PharmacyProjectGRA.Application.Abstractions.Locations;
using PharmacyProjectGRA.Application.Abstractions.SupplyChain;
using PharmacyProjectGRA.Application.DTOs.SupplyChain;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Infrastructure.Persistence;

using Microsoft.Extensions.Logging;

namespace PharmacyProjectGRA.Infrastructure.Services;

public sealed class SupplyChainService(
    PharmacyDbContext db,
    UserManager<AppUser> userManager,
    INotificationService notifications,
    IRoutingService routingService,
    Microsoft.Extensions.Logging.ILogger<SupplyChainService> logger) : ISupplyChainService
{
    public async Task<AdminSupplyOversightDto> GetAdminOversightAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var since = now.AddDays(-30);
        var expiringBefore = now.AddDays(90);

        var activeWarehouses = await db.WarehouseProfiles.AsNoTracking()
            .CountAsync(x => x.IsApproved && x.AppUser.IsActive, ct);
        var activePharmacies = await db.PharmacyProfiles.AsNoTracking()
            .CountAsync(x => x.IsApproved && x.AppUser.IsActive, ct);
        var ordersLast30Days = await db.PharmacySupplyOrders.AsNoTracking()
            .CountAsync(x => x.CreatedAtUtc >= since, ct);
        var pendingOrders = await db.PharmacySupplyOrders.AsNoTracking().CountAsync(x =>
            x.Status == SupplyOrderStatuses.Submitted ||
            x.Status == SupplyOrderStatuses.Accepted ||
            x.Status == SupplyOrderStatuses.Preparing ||
            x.Status == SupplyOrderStatuses.ReadyForDispatch, ct);
        var activeShipments = await db.DeliveryShipments.AsNoTracking().CountAsync(x =>
            x.Status != ShipmentStatuses.Delivered &&
            x.Status != ShipmentStatuses.PartiallyDelivered &&
            x.Status != ShipmentStatuses.Failed &&
            x.Status != ShipmentStatuses.Returned, ct);
        var deliveredLast30Days = await db.DeliveryShipments.AsNoTracking().CountAsync(x =>
            x.DeliveredAtUtc >= since &&
            (x.Status == ShipmentStatuses.Delivered || x.Status == ShipmentStatuses.PartiallyDelivered), ct);
        var failedShipmentsLast30Days = await db.DeliveryShipments.AsNoTracking().CountAsync(x =>
            x.CreatedAtUtc >= since &&
            (x.Status == ShipmentStatuses.Failed || x.Status == ShipmentStatuses.Returned), ct);
        var unpaidInvoices = await db.SupplyInvoices.AsNoTracking().CountAsync(x =>
            x.Status != SupplyInvoiceStatuses.Cancelled &&
            x.PaymentStatus != SupplyPaymentStatuses.Paid &&
            x.PaymentStatus != SupplyPaymentStatuses.Refunded, ct);
        var overdueInvoices = await db.SupplyInvoices.AsNoTracking().CountAsync(x =>
            x.Status != SupplyInvoiceStatuses.Cancelled &&
            x.PaymentStatus != SupplyPaymentStatuses.Paid &&
            x.DueAtUtc < now, ct);
        var openReturns = await db.SupplyReturns.AsNoTracking().CountAsync(x =>
            x.Status == SupplyReturnStatuses.Requested ||
            x.Status == SupplyReturnStatuses.Approved ||
            x.Status == SupplyReturnStatuses.Collected, ct);
        var completedReturnsLast30Days = await db.SupplyReturns.AsNoTracking().CountAsync(x =>
            x.Status == SupplyReturnStatuses.Completed && x.CreatedAtUtc >= since, ct);
        var activeRecalls = await db.MedicineRecalls.AsNoTracking()
            .CountAsync(x => x.Status == MedicineRecallStatuses.Active, ct);
        var lowStockBatches = await db.MedicineBatches.AsNoTracking().CountAsync(x =>
            x.IsActive && x.ExpiryDateUtc > now && x.QuantityAvailable - x.QuantityReserved <= 10, ct);
        var expiringBatches = await db.MedicineBatches.AsNoTracking().CountAsync(x =>
            x.IsActive && x.ExpiryDateUtc > now && x.ExpiryDateUtc <= expiringBefore, ct);

        var closedShipments = deliveredLast30Days + failedShipmentsLast30Days;
        var deliverySuccessRate = closedShipments == 0
            ? 0m
            : Math.Round(deliveredLast30Days * 100m / closedShipments, 1);
        var returnRate = ordersLast30Days == 0
            ? 0m
            : Math.Round(completedReturnsLast30Days * 100m / ordersLast30Days, 1);

        return new AdminSupplyOversightDto(
            activeWarehouses, activePharmacies, ordersLast30Days, pendingOrders,
            activeShipments, deliveredLast30Days, failedShipmentsLast30Days,
            unpaidInvoices, overdueInvoices, openReturns, completedReturnsLast30Days,
            activeRecalls, lowStockBatches, expiringBatches, deliverySuccessRate, returnRate);
    }

    public async Task<SupplyDashboardDto> GetWarehouseDashboardAsync(Guid userId, CancellationToken ct)
    {
        var warehouse = await WarehouseAsync(userId, ct);
        var now = DateTime.UtcNow;
        var batchStats = await db.MedicineBatches.AsNoTracking()
            .Where(x => x.WarehouseProfileId == warehouse.Id)
            .GroupBy(_ => 1)
            .Select(group => new
            {
                ActiveBatches = group.Count(x => x.IsActive && x.ExpiryDateUtc > now),
                LowStockBatches = group.Count(x => x.IsActive && x.QuantityAvailable - x.QuantityReserved <= 10),
                ExpiringBatches = group.Count(x => x.IsActive && x.ExpiryDateUtc <= now.AddDays(90)),
                InventoryValue = group.Where(x => x.IsActive)
                    .Sum(x => (decimal?)(x.QuantityAvailable * x.PurchasePrice)) ?? 0m
            })
            .SingleOrDefaultAsync(ct);
        var alertBatches = await db.MedicineBatches.AsNoTracking()
            .Include(x => x.Medicine)
            .Where(x => x.WarehouseProfileId == warehouse.Id && x.IsActive &&
                        (x.QuantityAvailable - x.QuantityReserved <= 10 || x.ExpiryDateUtc <= now.AddDays(90)))
            .OrderBy(x => x.ExpiryDateUtc)
            .Take(10)
            .ToListAsync(ct);
        var orders = await OrderQuery().Where(x => x.WarehouseProfileId == warehouse.Id)
            .OrderByDescending(x => x.CreatedAtUtc).Take(8).ToListAsync(ct);
        var pendingOrders = await db.PharmacySupplyOrders.CountAsync(x =>
            x.WarehouseProfileId == warehouse.Id &&
            (x.Status == SupplyOrderStatuses.Submitted ||
             x.Status == SupplyOrderStatuses.Accepted ||
             x.Status == SupplyOrderStatuses.Preparing), ct);
        var activeDeliveries = await db.DeliveryShipments.CountAsync(x =>
            x.PharmacySupplyOrder.WarehouseProfileId == warehouse.Id &&
            x.Status != ShipmentStatuses.Delivered &&
            x.Status != ShipmentStatuses.Failed &&
            x.Status != ShipmentStatuses.Returned, ct);

        return new SupplyDashboardDto(
            batchStats?.ActiveBatches ?? 0,
            batchStats?.LowStockBatches ?? 0,
            batchStats?.ExpiringBatches ?? 0,
            pendingOrders,
            activeDeliveries,
            batchStats?.InventoryValue ?? 0m,
            orders.Select(MapOrder).ToList(),
            alertBatches.Select(MapBatch).ToList());
    }

    public async Task<IReadOnlyList<MedicineBatchDto>> GetWarehouseBatchesAsync(Guid userId, string? query, CancellationToken ct)
    {
        var warehouse = await WarehouseAsync(userId, ct);
        var source = db.MedicineBatches.AsNoTracking().Include(x => x.Medicine)
            .Where(x => x.WarehouseProfileId == warehouse.Id);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            var normalizedName = MedicineNameNormalizer.Normalize(term);
            source = source.Where(x => x.Medicine.Name.Contains(term) ||
                (normalizedName.Length > 0 && x.Medicine.ArabicNameNormalized != null && x.Medicine.ArabicNameNormalized.Contains(normalizedName)) ||
                (normalizedName.Length > 0 && x.Medicine.Aliases.Any(alias => alias.NormalizedValue.Contains(normalizedName))) ||
                x.BatchNumber.Contains(term) ||
                (x.StorageLocation != null && x.StorageLocation.Contains(term)));
        }
        return (await source.OrderBy(x => x.ExpiryDateUtc).ToListAsync(ct)).Select(MapBatch).ToList();
    }

    public async Task<IReadOnlyList<AdminMedicineBatchDto>> GetAdminBatchesAsync(string? query, CancellationToken ct)
    {
        var source = db.MedicineBatches.AsNoTracking()
            .Include(x => x.Medicine)
            .Include(x => x.WarehouseProfile)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            source = source.Where(x => x.WarehouseProfile.WarehouseName.Contains(term) ||
                x.Medicine.Name.Contains(term) || x.BatchNumber.Contains(term) ||
                (x.StorageLocation != null && x.StorageLocation.Contains(term)));
        }
        var items = await source.OrderBy(x => x.WarehouseProfile.WarehouseName)
            .ThenBy(x => x.ExpiryDateUtc).Take(1000).ToListAsync(ct);
        return items.Select(x => new AdminMedicineBatchDto(
            x.WarehouseProfileId, x.WarehouseProfile.WarehouseName, MapBatch(x))).ToList();
    }

    public async Task<MedicineBatchDto> UpsertBatchAsync(Guid userId, Guid? batchId, UpsertMedicineBatchRequest request, CancellationToken ct)
    {
        var warehouse = await WarehouseAsync(userId, ct);
        var batchNumber = request.BatchNumber?.Trim() ?? string.Empty;
        if (batchNumber.Length is < 1 or > 100 || request.QuantityAvailable < 0 ||
            request.PurchasePrice < 0 || request.WholesalePrice < 0 ||
            request.ExpiryDateUtc <= DateTime.UtcNow.Date ||
            request.ProductionDateUtc is not null && request.ProductionDateUtc.Value.Date > request.ExpiryDateUtc.Date)
            throw new InvalidOperationException("Batch quantity, price, or expiry date is invalid.");
        if (string.IsNullOrWhiteSpace(request.StorageLocation))
            throw new InvalidOperationException("موقع تخزين الدفعة مطلوب.");
        if (request.StorageLocation.Trim().Length > 100)
            throw new InvalidOperationException("يجب ألا يتجاوز موقع تخزين الدفعة 100 حرف.");
        if (!await db.Medicines.AnyAsync(x => x.Id == request.MedicineId, ct))
            throw new KeyNotFoundException("Medicine was not found.");

        MedicineBatch batch;
        if (batchId is null)
        {
            batch = new MedicineBatch { WarehouseProfileId = warehouse.Id };
            db.MedicineBatches.Add(batch);
        }
        else
        {
            batch = await db.MedicineBatches.Include(x => x.Medicine)
                .SingleOrDefaultAsync(x => x.Id == batchId && x.WarehouseProfileId == warehouse.Id, ct)
                ?? throw new KeyNotFoundException("Batch was not found.");
            if (request.QuantityAvailable < batch.QuantityReserved)
                throw new InvalidOperationException("Available quantity cannot be lower than the reserved quantity.");
            var isReferenced = await db.SupplyOrderItemBatchAllocations
                .AnyAsync(x => x.MedicineBatchId == batch.Id, ct);
            if (isReferenced &&
                (batch.MedicineId != request.MedicineId ||
                 !string.Equals(batch.BatchNumber, batchNumber, StringComparison.OrdinalIgnoreCase) ||
                 batch.ProductionDateUtc?.Date != request.ProductionDateUtc?.Date ||
                 batch.ExpiryDateUtc.Date != request.ExpiryDateUtc.Date))
                throw new InvalidOperationException(
                    "لا يمكن تغيير هوية أو تواريخ دفعة مرتبطة بطلبات. عدّل الكمية أو السعر أو موقع التخزين فقط.");
        }

        batch.MedicineId = request.MedicineId;
        batch.BatchNumber = batchNumber;
        batch.QuantityAvailable = request.QuantityAvailable;
        batch.PurchasePrice = request.PurchasePrice;
        batch.WholesalePrice = request.WholesalePrice;
        batch.ProductionDateUtc = request.ProductionDateUtc;
        batch.ExpiryDateUtc = request.ExpiryDateUtc.Date;
        batch.StorageLocation = request.StorageLocation.Trim();
        batch.IsActive = true;
        await db.SaveChangesAsync(ct);
        await db.Entry(batch).Reference(x => x.Medicine).LoadAsync(ct);
        return MapBatch(batch);
    }

    public async Task<IReadOnlyList<WarehouseMarketplaceDto>> GetMarketplaceAsync(Guid pharmacyUserId, string? query, CancellationToken ct)
    {
        var pharmacy = await PharmacyAsync(pharmacyUserId, ct);
        var warehouseSource = db.WarehouseProfiles.AsNoTracking()
            .Where(x => x.IsApproved && x.AppUser.IsActive);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            warehouseSource = warehouseSource.Where(x => x.WarehouseName.Contains(term) || x.City.Contains(term));
        }
        var warehouses = await warehouseSource
            .Select(x => new
            {
                Entity = x,
                Count = x.MedicineBatches.Count(b => b.IsActive && b.ExpiryDateUtc > DateTime.UtcNow && b.QuantityAvailable > b.QuantityReserved)
            }).ToListAsync(ct);
        return warehouses.Select(x => new WarehouseMarketplaceDto(
            x.Entity.Id, x.Entity.WarehouseName, x.Entity.City, x.Entity.Area, x.Entity.Address,
            x.Entity.MinimumOrderAmount, x.Entity.DeliveryFee, x.Count,
            DistanceKm(pharmacy.Latitude, pharmacy.Longitude, x.Entity.Latitude, x.Entity.Longitude)))
            .OrderBy(x => x.DistanceKm ?? double.MaxValue).ToList();
    }

    public async Task<IReadOnlyList<WarehouseCatalogItemDto>> GetWarehouseCatalogAsync(Guid warehouseId, string? query, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var source = db.MedicineBatches.AsNoTracking().Include(x => x.Medicine)
            .Where(x => x.WarehouseProfileId == warehouseId && x.WarehouseProfile.IsApproved &&
                        x.WarehouseProfile.AppUser.IsActive && x.IsActive && x.ExpiryDateUtc > now &&
                        x.QuantityAvailable > x.QuantityReserved);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            var normalizedName = MedicineNameNormalizer.Normalize(term);
            source = source.Where(x => x.Medicine.Name.Contains(term) ||
                (normalizedName.Length > 0 && x.Medicine.ArabicNameNormalized != null && x.Medicine.ArabicNameNormalized.Contains(normalizedName)) ||
                (x.Medicine.ScientificName != null && x.Medicine.ScientificName.Contains(term)) ||
                (x.Medicine.ArabicScientificName != null && x.Medicine.ArabicScientificName.Contains(term)) ||
                (normalizedName.Length > 0 && x.Medicine.Aliases.Any(alias => alias.NormalizedValue.Contains(normalizedName))));
        }
        var batches = await source.ToListAsync(ct);
        return batches.GroupBy(x => new { x.MedicineId, x.Medicine.Name, x.Medicine.ScientificName })
            .Select(g => new WarehouseCatalogItemDto(g.Key.MedicineId, g.Key.Name, g.Key.ScientificName,
                g.Sum(x => x.QuantityAvailable - x.QuantityReserved), g.Min(x => x.WholesalePrice), g.Min(x => x.ExpiryDateUtc)))
            .OrderBy(x => x.MedicineName).ToList();
    }

    public async Task<SupplyOrderDto> CreateOrderAsync(Guid pharmacyUserId, CreateSupplyOrderRequest request, CancellationToken ct)
    {
        var pharmacy = await PharmacyAsync(pharmacyUserId, ct);
        var warehouse = await db.WarehouseProfiles.Include(x => x.AppUser)
            .SingleOrDefaultAsync(x => x.Id == request.WarehouseProfileId && x.IsApproved && x.AppUser.IsActive, ct)
            ?? throw new KeyNotFoundException("Warehouse was not found.");
        if (request.Items.Count == 0 || request.Items.Any(x => x.Quantity <= 0))
            throw new InvalidOperationException("Order must contain valid quantities.");

        Guid createdOrderId = Guid.Empty;
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var order = new PharmacySupplyOrder
            {
                PharmacyProfileId = pharmacy.Id,
                WarehouseProfileId = warehouse.Id,
                OrderCode = $"SO-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}",
                PharmacyNote = request.Note?.Trim()
            };
            db.PharmacySupplyOrders.Add(order);

            foreach (var requested in request.Items)
            {
                var remaining = requested.Quantity;
                var orderItem = new PharmacySupplyOrderItem
                {
                    MedicineId = requested.MedicineId,
                    RequestedQuantity = requested.Quantity,
                    ApprovedQuantity = requested.Quantity
                };
                decimal lineTotal = 0;
                var batches = await db.MedicineBatches.Include(x => x.Medicine)
                    .Where(x => x.WarehouseProfileId == warehouse.Id && x.MedicineId == requested.MedicineId &&
                                x.IsActive && x.ExpiryDateUtc > DateTime.UtcNow && x.QuantityAvailable > x.QuantityReserved)
                    .OrderBy(x => x.ExpiryDateUtc).ToListAsync(ct);
                foreach (var batch in batches)
                {
                    var reserved = Math.Min(remaining, batch.QuantityAvailable - batch.QuantityReserved);
                    if (reserved <= 0) continue;
                    batch.QuantityReserved += reserved;
                    orderItem.BatchAllocations.Add(new SupplyOrderItemBatchAllocation
                    {
                        MedicineBatchId = batch.Id,
                        ReservedQuantity = reserved,
                        UnitPrice = batch.WholesalePrice
                    });
                    lineTotal += reserved * batch.WholesalePrice;
                    remaining -= reserved;
                    if (remaining == 0) break;
                }
                if (remaining > 0)
                    throw new InvalidOperationException($"Insufficient warehouse stock for medicine {requested.MedicineId}.");
                orderItem.UnitPrice = Math.Round(lineTotal / requested.Quantity, 2);
                order.Items.Add(orderItem);
            }
            order.Subtotal = order.Items.Sum(x => x.BatchAllocations.Sum(a => a.ReservedQuantity * a.UnitPrice));
            order.DeliveryFee = warehouse.DeliveryFee;
            order.TotalAmount = order.Subtotal + order.DeliveryFee;
            if (order.TotalAmount < warehouse.MinimumOrderAmount)
                throw new InvalidOperationException($"Minimum order amount is {warehouse.MinimumOrderAmount}.");
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            createdOrderId = order.Id;
        });

        var createdOrder = await FindOrderAsync(createdOrderId, ct);
        await notifications.CreateAsync(warehouse.AppUserId, "SupplyOrder", "طلب توريد جديد",
            $"وصل طلب {createdOrder.OrderCode} من {pharmacy.PharmacyName}.", createdOrder.Id, nameof(PharmacySupplyOrder), ct);
        return MapOrder(createdOrder);
    }

    public async Task<IReadOnlyList<SupplyOrderDto>> GetMyOrdersAsync(Guid userId, string role, CancellationToken ct)
    {
        IQueryable<PharmacySupplyOrder> source = OrderQuery();
        source = role switch
        {
            ApplicationRoles.Warehouse => source.Where(x => x.WarehouseProfile.AppUserId == userId),
            ApplicationRoles.Pharmacy => source.Where(x => x.PharmacyProfile.AppUserId == userId),
            ApplicationRoles.Representative => source.Where(x => x.Shipment != null && x.Shipment.RepresentativeProfile!.AppUserId == userId),
            ApplicationRoles.Admin => source,
            _ => throw new UnauthorizedAccessException()
        };
        return (await source.OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct)).Select(MapOrder).ToList();
    }

    public async Task<SupplyOrderDto> UpdateOrderStatusAsync(Guid warehouseUserId, Guid orderId, UpdateSupplyOrderStatusRequest request, CancellationToken ct)
    {
        var warehouse = await db.WarehouseProfiles.AsNoTracking()
            .Include(x => x.AppUser)
            .SingleOrDefaultAsync(x => x.AppUserId == warehouseUserId, ct)
            ?? throw new KeyNotFoundException("Warehouse profile was not found.");
        if (!warehouse.AppUser.IsActive) throw new UnauthorizedAccessException("Warehouse account is suspended.");
        if (!warehouse.IsApproved) throw new InvalidOperationException("Warehouse account is awaiting administration approval.");
        var order = await OrderQuery().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == orderId, ct)
            ?? throw new KeyNotFoundException("Supply order was not found.");
        if (order.WarehouseProfileId != warehouse.Id) throw new UnauthorizedAccessException();
        var validTransition = (order.Status, request.Status) switch
        {
            (SupplyOrderStatuses.Submitted, SupplyOrderStatuses.Accepted) => true,
            (SupplyOrderStatuses.Accepted, SupplyOrderStatuses.Preparing) => true,
            (SupplyOrderStatuses.Preparing, SupplyOrderStatuses.ReadyForDispatch) => true,
            (SupplyOrderStatuses.Submitted or SupplyOrderStatuses.Accepted,
                SupplyOrderStatuses.Rejected or SupplyOrderStatuses.Cancelled) => true,
            _ => false
        };
        if (!validTransition)
            throw new InvalidOperationException("لا يمكن تجاوز مراحل الطلب أو تعديل طلب مغلق.");

        var now = DateTime.UtcNow;
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var affected = request.Status == SupplyOrderStatuses.Accepted
                ? await db.PharmacySupplyOrders
                    .Where(x => x.Id == order.Id &&
                                x.WarehouseProfileId == warehouse.Id &&
                                x.Status == order.Status)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Status, request.Status)
                        .SetProperty(x => x.WarehouseNote, request.Note == null ? null : request.Note.Trim())
                        .SetProperty(x => x.AcceptedAtUtc, now), ct)
                : await db.PharmacySupplyOrders
                    .Where(x => x.Id == order.Id &&
                                x.WarehouseProfileId == warehouse.Id &&
                                x.Status == order.Status)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Status, request.Status)
                        .SetProperty(x => x.WarehouseNote, request.Note == null ? null : request.Note.Trim()), ct);
            if (affected == 0)
                throw new InvalidOperationException(
                    "تغيّرت حالة الطلب قبل تنفيذ العملية. تم تحديث القائمة؛ راجع الحالة الحالية.");

            if (request.Status == SupplyOrderStatuses.Accepted && order.Invoice is null)
            {
                db.SupplyInvoices.Add(CreateInvoice(order));
                await db.SaveChangesAsync(ct);
            }
            if (request.Status is SupplyOrderStatuses.Rejected or SupplyOrderStatuses.Cancelled)
            {
                foreach (var allocation in order.Items.SelectMany(x => x.BatchAllocations))
                {
                    var quantity = allocation.ReservedQuantity;
                    await db.MedicineBatches
                        .Where(x => x.Id == allocation.MedicineBatchId)
                        .ExecuteUpdateAsync(setters => setters.SetProperty(
                            x => x.QuantityReserved,
                            x => x.QuantityReserved >= quantity
                                ? x.QuantityReserved - quantity
                                : 0), ct);
                }
            }
            await transaction.CommitAsync(ct);
        });
        db.ChangeTracker.Clear();

        order.Status = request.Status;
        try
        {
            await NotifyPharmacy(order, $"تم تحديث طلب التوريد إلى {request.Status}.", ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Order {OrderId} status changed to {Status}, but notification creation failed.", order.Id, request.Status);
            db.ChangeTracker.Clear();
        }
        return MapOrder(await FindOrderAsync(order.Id, ct));
    }

    public async Task<SupplyOrderDto> AssignShipmentAsync(Guid warehouseUserId, Guid orderId, AssignShipmentRequest request, CancellationToken ct)
    {
        try
        {
            return await AssignShipmentCoreAsync(warehouseUserId, orderId, request, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A previous click/request may have changed the shipment while this request
            // was being saved. Discard stale tracked entities and retry once idempotently.
            db.ChangeTracker.Clear();
            try
            {
                return await AssignShipmentCoreAsync(warehouseUserId, orderId, request, ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
                var current = await FindOrderAsync(orderId, ct);
                if (current.Shipment?.RepresentativeProfileId == request.RepresentativeProfileId &&
                    current.Shipment.Status == ShipmentStatuses.Assigned)
                    return MapOrder(current);
                throw new InvalidOperationException(
                    "تغيّرت حالة الطلب أو المندوب أثناء الإسناد. تم تحديث البيانات؛ اختر المندوب المتاح ثم حاول مجددًا.");
            }
        }
    }

    private async Task<SupplyOrderDto> AssignShipmentCoreAsync(
        Guid warehouseUserId,
        Guid orderId,
        AssignShipmentRequest request,
        CancellationToken ct)
    {
        var warehouse = await db.WarehouseProfiles.AsNoTracking()
            .SingleOrDefaultAsync(x => x.AppUserId == warehouseUserId, ct)
            ?? throw new KeyNotFoundException("Warehouse profile was not found.");
        // Keep this query intentionally small. Loading the full order graph here caused
        // unrelated inventory/batch entities to remain tracked during shipment updates.
        var order = await db.PharmacySupplyOrders.AsNoTracking()
            .Include(x => x.Shipment)
            .Include(x => x.PharmacyProfile).ThenInclude(x => x.AppUser)
            .SingleOrDefaultAsync(x => x.Id == orderId, ct)
            ?? throw new KeyNotFoundException("Supply order was not found.");
        if (order.WarehouseProfileId != warehouse.Id) throw new UnauthorizedAccessException();
        if (order.Status != SupplyOrderStatuses.ReadyForDispatch)
            throw new InvalidOperationException("يجب تجهيز الطلب بالكامل قبل إسناده إلى مندوب.");
        var rep = await db.WarehouseRepresentativeProfiles.AsNoTracking().Include(x => x.AppUser)
            .SingleOrDefaultAsync(x => x.Id == request.RepresentativeProfileId && x.WarehouseProfileId == warehouse.Id, ct)
            ?? throw new KeyNotFoundException("Representative was not found.");
        if (!rep.AppUser.IsActive || !rep.IsEnabled)
            throw new InvalidOperationException("The selected representative account is suspended.");
        if (!rep.IsAvailable || !IsOnShift(rep, DateTime.Now))
            throw new InvalidOperationException("المندوب غير متاح حاليًا أو خارج ساعات عمله.");
        var hasAnotherActiveDelivery = await db.DeliveryShipments.AnyAsync(x =>
            x.RepresentativeProfileId == rep.Id &&
            x.PharmacySupplyOrderId != order.Id &&
            x.Status != ShipmentStatuses.Delivered &&
            x.Status != ShipmentStatuses.Failed &&
            x.Status != ShipmentStatuses.Returned, ct);
        if (hasAnotherActiveDelivery)
            throw new InvalidOperationException("The selected representative is currently assigned to another active delivery.");
        DeliveryShipment? assignedShipment = null;

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var shipment = await db.DeliveryShipments.AsNoTracking()
                .SingleOrDefaultAsync(x => x.PharmacySupplyOrderId == order.Id, ct);
            var wasAlreadyAssignedToSameRepresentative =
                shipment?.RepresentativeProfileId == rep.Id &&
                shipment.Status == ShipmentStatuses.Assigned;
            if (shipment?.RepresentativeProfileId is Guid previousRepresentativeId &&
                previousRepresentativeId != rep.Id)
            {
                await db.WarehouseRepresentativeProfiles
                    .Where(x => x.Id == previousRepresentativeId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsAvailable, true), ct);
            }

            if (shipment is null)
            {
                shipment = new DeliveryShipment
                {
                    PharmacySupplyOrderId = order.Id,
                    RepresentativeProfileId = rep.Id,
                    ShipmentCode = $"SH-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}",
                    PickupQrToken = Convert.ToHexString(Guid.NewGuid().ToByteArray()),
                    PackageCount = Math.Max(1, request.PackageCount),
                    Status = ShipmentStatuses.Assigned
                };
                db.DeliveryShipments.Add(shipment);
            }
            else
            {
                var shipmentRows = await db.DeliveryShipments
                    .Where(x => x.Id == shipment.Id)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.RepresentativeProfileId, rep.Id)
                        .SetProperty(x => x.PackageCount, Math.Max(1, request.PackageCount))
                        .SetProperty(x => x.Status, ShipmentStatuses.Assigned), ct);
                if (shipmentRows == 0)
                    throw new InvalidOperationException("The shipment changed while assigning it. Refresh the orders and try again.");
            }

            var representativeRows = await db.WarehouseRepresentativeProfiles
                .Where(x => x.Id == rep.Id && x.AppUser.IsActive && x.IsEnabled && x.IsAvailable)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsAvailable, false), ct);
            if (representativeRows == 0)
                throw new InvalidOperationException("The selected representative is no longer available.");

            var orderRows = await db.PharmacySupplyOrders
                .Where(x => x.Id == order.Id && x.WarehouseProfileId == warehouse.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, SupplyOrderStatuses.ReadyForDispatch), ct);
            if (orderRows == 0)
                throw new InvalidOperationException("The supply order is no longer available.");

            if (!wasAlreadyAssignedToSameRepresentative)
            {
                db.DeliveryTrackingEvents.Add(new DeliveryTrackingEvent
                {
                    DeliveryShipmentId = shipment.Id,
                    ChangedByUserId = warehouseUserId,
                    Status = ShipmentStatuses.Assigned,
                    Note = $"Assigned to representative {rep.AppUser.FullName}."
                });
            }
            // Only new rows are tracked here. Existing rows were updated atomically in SQL,
            // so EF cannot fail because of a stale tracked entity.
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            assignedShipment = shipment;
        });
        db.ChangeTracker.Clear();
        var completedShipment = assignedShipment
            ?? throw new InvalidOperationException("Shipment assignment did not produce a shipment.");
        try
        {
            await notifications.CreateAsync(rep.AppUserId, "Delivery", "مهمة توصيل جديدة",
                $"تم إسناد الشحنة {completedShipment.ShipmentCode} إليك لتوصيلها إلى {order.PharmacyProfile.PharmacyName}، " +
                $"{order.PharmacyProfile.Area}، {order.PharmacyProfile.Address}. هاتف الصيدلية: {order.PharmacyProfile.AppUser.PhoneNumber ?? "غير مضاف"}.",
                completedShipment.Id, nameof(DeliveryShipment), ct);
            await NotifyPharmacy(order, "تم تجهيز الطلب وإسناده إلى مندوب التوصيل.", ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Shipment {ShipmentId} was assigned, but one or more notifications could not be created.", completedShipment.Id);
            db.ChangeTracker.Clear();
        }
        return MapOrder(await FindOrderAsync(orderId, ct));
    }

    public async Task<IReadOnlyList<RepresentativeDto>> GetRepresentativesAsync(Guid warehouseUserId, CancellationToken ct)
    {
        var warehouse = await WarehouseAsync(warehouseUserId, ct);
        var representatives = await db.WarehouseRepresentativeProfiles.AsNoTracking()
            .Include(x => x.AppUser)
            .Where(x => x.WarehouseProfileId == warehouse.Id)
            .OrderBy(x => x.AppUser.FullName)
            .ToListAsync(ct);
        var shipmentCounts = await db.DeliveryShipments.AsNoTracking()
            .Where(x => x.RepresentativeProfileId != null &&
                        x.PharmacySupplyOrder.WarehouseProfileId == warehouse.Id)
            .GroupBy(x => x.RepresentativeProfileId!.Value)
            .Select(x => new
            {
                RepresentativeId = x.Key,
                Active = x.Count(s => s.Status != ShipmentStatuses.Delivered &&
                                      s.Status != ShipmentStatuses.Failed &&
                                      s.Status != ShipmentStatuses.Returned),
                Completed = x.Count(s => s.Status == ShipmentStatuses.Delivered)
            }).ToDictionaryAsync(x => x.RepresentativeId, ct);
        return representatives.Select(x =>
        {
            shipmentCounts.TryGetValue(x.Id, out var counts);
            var onShift = IsOnShift(x, DateTime.Now);
            return MapRepresentative(x, counts?.Active ?? 0, counts?.Completed ?? 0, onShift);
        }).ToList();
    }

    public async Task<IReadOnlyList<AdminRepresentativeDto>> GetAdminRepresentativesAsync(string? query, CancellationToken ct)
    {
        var source = db.WarehouseRepresentativeProfiles.AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x.WarehouseProfile)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            source = source.Where(x => x.WarehouseProfile.WarehouseName.Contains(term) ||
                x.AppUser.FullName.Contains(term) || x.EmployeeCode.Contains(term));
        }
        var representatives = await source.OrderBy(x => x.WarehouseProfile.WarehouseName)
            .ThenBy(x => x.AppUser.FullName).Take(1000).ToListAsync(ct);
        var ids = representatives.Select(x => x.Id).ToList();
        var shipmentCounts = await db.DeliveryShipments.AsNoTracking()
            .Where(x => x.RepresentativeProfileId != null && ids.Contains(x.RepresentativeProfileId.Value))
            .GroupBy(x => x.RepresentativeProfileId!.Value)
            .Select(x => new
            {
                RepresentativeId = x.Key,
                Active = x.Count(s => s.Status != ShipmentStatuses.Delivered && s.Status != ShipmentStatuses.Failed && s.Status != ShipmentStatuses.Returned),
                Completed = x.Count(s => s.Status == ShipmentStatuses.Delivered)
            }).ToDictionaryAsync(x => x.RepresentativeId, ct);
        return representatives.Select(x =>
        {
            shipmentCounts.TryGetValue(x.Id, out var counts);
            return new AdminRepresentativeDto(x.WarehouseProfileId, x.WarehouseProfile.WarehouseName,
                MapRepresentative(x, counts?.Active ?? 0, counts?.Completed ?? 0, IsOnShift(x, DateTime.Now)));
        }).ToList();
    }

    public async Task<RepresentativeDto> CreateRepresentativeAsync(Guid warehouseUserId, CreateRepresentativeRequest request, CancellationToken ct)
    {
        var warehouse = await WarehouseAsync(warehouseUserId, ct);
        var user = new AppUser { UserName = request.Email.Trim(), Email = request.Email.Trim(), FullName = request.FullName.Trim(), EmailConfirmed = true };
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(" ", result.Errors.Select(x => x.Description)));
        await userManager.AddToRoleAsync(user, ApplicationRoles.Representative);
        var rep = new WarehouseRepresentativeProfile
        {
            AppUserId = user.Id, AppUser = user, WarehouseProfileId = warehouse.Id, EmployeeCode = request.EmployeeCode.Trim(),
            VehiclePlateNumber = request.VehiclePlateNumber?.Trim()
        };
        db.WarehouseRepresentativeProfiles.Add(rep);
        await db.SaveChangesAsync(ct);
        return MapRepresentative(rep, 0, 0, true);
    }

    public async Task<RepresentativeDto> UpdateRepresentativeAsync(
        Guid warehouseUserId,
        Guid representativeId,
        UpdateRepresentativeRequest request,
        CancellationToken ct)
    {
        var warehouse = await WarehouseAsync(warehouseUserId, ct);
        var representative = await db.WarehouseRepresentativeProfiles
            .Include(x => x.AppUser)
            .SingleOrDefaultAsync(x => x.Id == representativeId && x.WarehouseProfileId == warehouse.Id, ct)
            ?? throw new KeyNotFoundException("Representative was not found.");
        var days = request.WorkingDays.Distinct().Order().ToArray();
        if (days.Any(x => x is < 0 or > 6))
            throw new InvalidOperationException("أيام العمل غير صالحة.");
        if (request.IsEnabled && days.Length == 0)
            throw new InvalidOperationException("اختر يوم عمل واحدًا على الأقل عند تفعيل حساب المندوب.");
        if ((request.ShiftStart is null) != (request.ShiftEnd is null))
            throw new InvalidOperationException("يجب إدخال بداية الوردية ونهايتها معًا أو تركهما فارغين.");
        if (request.ShiftStart is not null && request.ShiftEnd is not null &&
            request.ShiftStart == request.ShiftEnd)
            throw new InvalidOperationException("وقت بداية الوردية ونهايتها يجب أن يكونا مختلفين.");
        var activeDeliveries = await db.DeliveryShipments.CountAsync(x =>
            x.RepresentativeProfileId == representative.Id &&
            x.Status != ShipmentStatuses.Delivered &&
            x.Status != ShipmentStatuses.Failed &&
            x.Status != ShipmentStatuses.Returned, ct);
        if ((!request.IsEnabled || !request.IsAvailable) && activeDeliveries > 0)
            throw new InvalidOperationException("لا يمكن إيقاف المندوب أثناء وجود شحنة فعالة مسندة إليه.");

        representative.AppUser.FullName = request.FullName.Trim();
        representative.EmployeeCode = request.EmployeeCode.Trim();
        representative.VehiclePlateNumber = request.VehiclePlateNumber?.Trim();
        representative.IsEnabled = request.IsEnabled;
        representative.AppUser.IsActive = request.IsEnabled;
        representative.IsAvailable = request.IsEnabled && request.IsAvailable;
        representative.WorkingDays = string.Join(",", days);
        representative.ShiftStart = request.ShiftStart;
        representative.ShiftEnd = request.ShiftEnd;
        representative.AvailabilityNote = request.AvailabilityNote?.Trim();
        representative.AvailabilityChangedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        await notifications.CreateAsync(
            representative.AppUserId,
            "RepresentativeSchedule",
            request.IsEnabled ? "تحديث إعدادات العمل" : "تم إيقاف حساب المندوب",
            request.IsEnabled
                ? "حدّث المستودع ساعات عملك وحالة توفرك. راجع لوحة المهام."
                : "أوقف المستودع حسابك مؤقتًا. تواصل مع إدارة المستودع للمزيد.",
            representative.Id,
            nameof(WarehouseRepresentativeProfile),
            ct);
        var completed = await db.DeliveryShipments.CountAsync(x =>
            x.RepresentativeProfileId == representative.Id &&
            x.Status == ShipmentStatuses.Delivered, ct);
        return MapRepresentative(
            representative,
            activeDeliveries,
            completed,
            IsOnShift(representative, DateTime.Now));
    }

    public async Task<IReadOnlyList<SupplyInvoiceDto>> GetInvoicesAsync(
        Guid userId,
        string role,
        string? status,
        CancellationToken ct)
    {
        await EnsureMissingInvoicesAsync(userId, role, ct);
        var source = InvoiceQuery();
        if (role == ApplicationRoles.Warehouse)
            source = source.Where(x => x.PharmacySupplyOrder.WarehouseProfile.AppUserId == userId);
        else if (role == ApplicationRoles.Pharmacy)
            source = source.Where(x => x.PharmacySupplyOrder.PharmacyProfile.AppUserId == userId);
        else if (role != ApplicationRoles.Admin)
            throw new UnauthorizedAccessException();
        if (!string.IsNullOrWhiteSpace(status))
            source = source.Where(x => x.PaymentStatus == status || x.Status == status);
        var invoices = await source.OrderByDescending(x => x.IssuedAtUtc).Take(200).ToListAsync(ct);
        return invoices.Select(MapInvoice).ToList();
    }

    public async Task<SupplyInvoiceDto> GetInvoiceAsync(
        Guid userId,
        string role,
        Guid invoiceId,
        CancellationToken ct)
    {
        var invoice = await InvoiceQuery().SingleOrDefaultAsync(x => x.Id == invoiceId, ct)
            ?? throw new KeyNotFoundException("Invoice was not found.");
        EnsureInvoiceAccess(invoice, userId, role);
        return MapInvoice(invoice);
    }

    public async Task<SupplyInvoiceDto> UpdateInvoiceAsync(
        Guid warehouseUserId,
        Guid invoiceId,
        UpdateSupplyInvoiceRequest request,
        CancellationToken ct)
    {
        var invoice = await InvoiceQuery().SingleOrDefaultAsync(x => x.Id == invoiceId, ct)
            ?? throw new KeyNotFoundException("Invoice was not found.");
        if (invoice.PharmacySupplyOrder.WarehouseProfile.AppUserId != warehouseUserId)
            throw new UnauthorizedAccessException();
        if (invoice.PaymentStatus == SupplyPaymentStatuses.Paid ||
            invoice.Status == SupplyInvoiceStatuses.Cancelled)
            throw new InvalidOperationException("لا يمكن تعديل فاتورة مدفوعة أو ملغاة.");
        if (request.DueAtUtc.Date < DateTime.UtcNow.Date)
            throw new InvalidOperationException("تاريخ الاستحقاق لا يمكن أن يكون في الماضي.");
        if (request.DiscountAmount < 0 || request.TaxAmount < 0 ||
            request.DiscountAmount > invoice.Subtotal + invoice.DeliveryFee)
            throw new InvalidOperationException("قيم الخصم أو الضريبة غير صالحة.");
        if (request.PaymentMethod is not (
            SupplyPaymentMethods.CashOnDelivery or
            SupplyPaymentMethods.BankTransfer or
            SupplyPaymentMethods.Credit))
            throw new InvalidOperationException("طريقة الدفع غير مدعومة.");

        invoice.PaymentMethod = request.PaymentMethod;
        invoice.DueAtUtc = request.DueAtUtc;
        invoice.DiscountAmount = request.DiscountAmount;
        invoice.TaxAmount = request.TaxAmount;
        invoice.TotalAmount = invoice.Subtotal + invoice.DeliveryFee -
                              invoice.DiscountAmount + invoice.TaxAmount;
        invoice.WarehouseNote = request.WarehouseNote?.Trim();
        await db.SaveChangesAsync(ct);
        await notifications.CreateAsync(
            invoice.PharmacySupplyOrder.PharmacyProfile.AppUserId,
            "SupplyInvoice",
            "تم تحديث فاتورة التوريد",
            $"تم تحديث الفاتورة {invoice.InvoiceNumber}. الإجمالي {invoice.TotalAmount:N0} ل.س، والاستحقاق {invoice.DueAtUtc:yyyy-MM-dd}.",
            invoice.Id,
            nameof(SupplyInvoice),
            ct);
        return MapInvoice(invoice);
    }

    public async Task<SupplyInvoiceDto> RecordPaymentAsync(
        Guid userId,
        string role,
        Guid invoiceId,
        RecordSupplyPaymentRequest request,
        CancellationToken ct)
    {
        var invoice = await InvoiceQuery().AsNoTracking().SingleOrDefaultAsync(x => x.Id == invoiceId, ct)
            ?? throw new KeyNotFoundException("Invoice was not found.");
        EnsureInvoiceAccess(invoice, userId, role);
        if (role is not (ApplicationRoles.Warehouse or ApplicationRoles.Pharmacy))
            throw new UnauthorizedAccessException();
        if (invoice.Status == SupplyInvoiceStatuses.Cancelled)
            throw new InvalidOperationException("الفاتورة ملغاة.");
        if (request.Method is not (
            SupplyPaymentMethods.CashOnDelivery or
            SupplyPaymentMethods.BankTransfer or
            SupplyPaymentMethods.Credit))
            throw new InvalidOperationException("طريقة الدفع غير مدعومة.");

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var current = await db.SupplyInvoices.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == invoiceId, ct)
                ?? throw new KeyNotFoundException("Invoice was not found.");
            if (current.Status == SupplyInvoiceStatuses.Cancelled)
                throw new InvalidOperationException("الفاتورة ملغاة.");
            var remaining = Math.Max(0, current.TotalAmount - current.PaidAmount);
            if (request.Amount <= 0 || request.Amount > remaining)
                throw new InvalidOperationException("مبلغ الدفعة يجب أن يكون أكبر من صفر وألا يتجاوز الرصيد المتبقي الحالي.");

            var paidAt = DateTime.UtcNow;
            var newPaidAmount = current.PaidAmount + request.Amount;
            var fullyPaid = newPaidAmount >= current.TotalAmount;
            var updatedRows = await db.SupplyInvoices
                .Where(x => x.Id == invoiceId && x.PaidAmount == current.PaidAmount)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.PaidAmount, newPaidAmount)
                    .SetProperty(x => x.PaymentMethod, request.Method)
                    .SetProperty(x => x.PaymentStatus, fullyPaid ? SupplyPaymentStatuses.Paid : SupplyPaymentStatuses.PartiallyPaid)
                    .SetProperty(x => x.Status, fullyPaid ? SupplyInvoiceStatuses.Paid : SupplyInvoiceStatuses.PartiallyPaid)
                    .SetProperty(x => x.PaidAtUtc, fullyPaid ? paidAt : null), ct);
            if (updatedRows == 0)
                throw new InvalidOperationException("تغيّر رصيد الفاتورة أثناء تسجيل الدفعة. تم تحديث البيانات؛ راجع الرصيد الحالي ثم أعد المحاولة.");

            db.SupplyPayments.Add(new SupplyPayment
            {
                SupplyInvoiceId = invoiceId,
                Amount = request.Amount,
                Method = request.Method,
                Status = SupplyPaymentStatuses.Paid,
                ReferenceNumber = request.ReferenceNumber?.Trim(),
                Note = request.Note?.Trim(),
                RecordedByUserId = userId,
                PaidAtUtc = paidAt
            });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        });

        db.ChangeTracker.Clear();
        invoice = await InvoiceQuery().AsNoTracking().SingleAsync(x => x.Id == invoiceId, ct);

        var recipientId = role == ApplicationRoles.Warehouse
            ? invoice.PharmacySupplyOrder.PharmacyProfile.AppUserId
            : invoice.PharmacySupplyOrder.WarehouseProfile.AppUserId;
        try
        {
            await notifications.CreateAsync(
                recipientId,
                "SupplyPayment",
                "تم تسجيل دفعة على فاتورة التوريد",
                $"تم تسجيل {request.Amount:N0} ل.س على الفاتورة {invoice.InvoiceNumber}. المتبقي {Math.Max(0, invoice.TotalAmount - invoice.PaidAmount):N0} ل.س.",
                invoice.Id,
                nameof(SupplyInvoice),
                ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Payment for invoice {InvoiceId} was saved, but notification creation failed.", invoice.Id);
            db.ChangeTracker.Clear();
        }
        return MapInvoice(invoice);
    }

    public async Task<SupplyOrderDto> UpdateShipmentStatusAsync(Guid representativeUserId, Guid shipmentId, UpdateShipmentStatusRequest request, CancellationToken ct)
    {
        var rep = await db.WarehouseRepresentativeProfiles.AsNoTracking()
            .Include(x => x.AppUser)
            .Include(x => x.WarehouseProfile)
            .SingleOrDefaultAsync(x => x.AppUserId == representativeUserId, ct)
            ?? throw new KeyNotFoundException("Representative profile was not found.");
        if (!rep.AppUser.IsActive) throw new UnauthorizedAccessException("Representative account is suspended.");
        if (!rep.WarehouseProfile.IsApproved) throw new InvalidOperationException("The related warehouse is not approved.");

        var shipment = await db.DeliveryShipments.AsNoTracking()
            .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.PharmacyProfile)
            .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.WarehouseProfile).ThenInclude(x => x.AppUser)
            .SingleOrDefaultAsync(x => x.Id == shipmentId && x.RepresentativeProfileId == rep.Id, ct)
            ?? throw new KeyNotFoundException("Shipment was not found.");
        var expectedNextStatus = shipment.Status switch
        {
            ShipmentStatuses.Assigned => ShipmentStatuses.Loading,
            ShipmentStatuses.Loading => ShipmentStatuses.OutForDelivery,
            ShipmentStatuses.OutForDelivery => ShipmentStatuses.Arrived,
            _ => null
        };
        if (shipment.Status is ShipmentStatuses.Delivered or ShipmentStatuses.Failed or ShipmentStatuses.Returned)
            throw new InvalidOperationException("هذه الشحنة مغلقة ولا يمكن تعديل حالتها.");
        var isExceptionalStatus = request.Status is ShipmentStatuses.Failed or ShipmentStatuses.Returned;
        if (isExceptionalStatus && string.IsNullOrWhiteSpace(request.Note))
            throw new InvalidOperationException("يجب توضيح سبب تعذر التسليم أو إعادة الشحنة.");
        if (!isExceptionalStatus && request.Status != expectedNextStatus)
            throw new InvalidOperationException("لا يمكن تجاوز مراحل الشحنة. حدّثها بالترتيب من التحميل إلى الانطلاق ثم الوصول.");

        var now = DateTime.UtcNow;
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var shipmentRows = await db.DeliveryShipments
                .Where(x => x.Id == shipment.Id &&
                            x.RepresentativeProfileId == rep.Id &&
                            x.Status == shipment.Status)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.Status, request.Status)
                    .SetProperty(x => x.DispatchedAtUtc,
                        request.Status == ShipmentStatuses.OutForDelivery ? now : shipment.DispatchedAtUtc), ct);
            if (shipmentRows == 0)
                throw new InvalidOperationException("تغيّرت حالة الشحنة للتو. حدّث القائمة ثم أعد المحاولة.");

            if (request.Status == ShipmentStatuses.OutForDelivery)
            {
                await db.PharmacySupplyOrders
                    .Where(x => x.Id == shipment.PharmacySupplyOrderId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Status, SupplyOrderStatuses.OutForDelivery), ct);
            }
            db.DeliveryTrackingEvents.Add(new DeliveryTrackingEvent
            {
                DeliveryShipmentId = shipment.Id,
                ChangedByUserId = representativeUserId,
                Status = request.Status,
                Note = request.Note?.Trim(),
                Latitude = request.Latitude,
                Longitude = request.Longitude
            });
            if (request.Status is ShipmentStatuses.Failed or ShipmentStatuses.Returned)
            {
                await db.WarehouseRepresentativeProfiles
                    .Where(x => x.Id == rep.Id)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsAvailable, true), ct);
                await db.PharmacySupplyOrders
                    .Where(x => x.Id == shipment.PharmacySupplyOrderId)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Status, SupplyOrderStatuses.ReadyForDispatch), ct);
            }
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        });
        db.ChangeTracker.Clear();

        shipment.Status = request.Status;
        if (request.Status == ShipmentStatuses.OutForDelivery)
        {
            shipment.DispatchedAtUtc = now;
            shipment.PharmacySupplyOrder.Status = SupplyOrderStatuses.OutForDelivery;
        }
        else if (request.Status is ShipmentStatuses.Failed or ShipmentStatuses.Returned)
        {
            shipment.PharmacySupplyOrder.Status = SupplyOrderStatuses.ReadyForDispatch;
        }
        var localizedStatus = request.Status switch
        {
            ShipmentStatuses.Loading => "جاري تحميل الطلب وتجهيزه داخل المستودع",
            ShipmentStatuses.OutForDelivery => "انطلق المندوب وأصبحت الشحنة في الطريق",
            ShipmentStatuses.Arrived => "وصل المندوب إلى الصيدلية وبانتظار تأكيد الاستلام",
            ShipmentStatuses.Failed => "تعذر تسليم الشحنة",
            ShipmentStatuses.Returned => "أُعيدت الشحنة إلى المستودع",
            _ => request.Status
        };
        try
        {
            await NotifyPharmacy(shipment.PharmacySupplyOrder, localizedStatus, ct);
            await notifications.CreateAsync(
                shipment.PharmacySupplyOrder.WarehouseProfile.AppUserId,
                "DeliveryTracking",
                "تحديث من مندوب التوصيل",
                $"حدّث {rep.AppUser.FullName} حالة الشحنة {shipment.ShipmentCode} إلى {request.Status}.",
                shipment.Id,
                nameof(DeliveryShipment),
                ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Shipment {ShipmentId} status changed to {Status}, but notifications could not be created.", shipment.Id, request.Status);
            db.ChangeTracker.Clear();
        }
        return MapOrder(await FindOrderAsync(shipment.PharmacySupplyOrderId, ct));
    }

    public async Task<RepresentativeRouteDto> GetRepresentativeRouteAsync(
        Guid representativeUserId,
        Guid shipmentId,
        RepresentativeRouteRequest request,
        CancellationToken ct)
    {
        var representative = await RepresentativeAsync(representativeUserId, ct);
        var shipment = await db.DeliveryShipments.AsNoTracking()
            .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.PharmacyProfile)
            .SingleOrDefaultAsync(
                x => x.Id == shipmentId && x.RepresentativeProfileId == representative.Id,
                ct)
            ?? throw new KeyNotFoundException("Shipment was not found.");

        var pharmacy = shipment.PharmacySupplyOrder.PharmacyProfile;
        if (pharmacy.Latitude is null || pharmacy.Longitude is null)
            throw new InvalidOperationException("موقع الصيدلية غير محدد، يرجى التواصل معها قبل الانطلاق.");

        var route = await routingService.GetDrivingRouteAsync(
            request.Latitude,
            request.Longitude,
            pharmacy.Latitude.Value,
            pharmacy.Longitude.Value,
            ct);

        return new RepresentativeRouteDto(
            shipment.Id,
            shipment.ShipmentCode,
            pharmacy.PharmacyName,
            pharmacy.Address,
            request.Latitude,
            request.Longitude,
            pharmacy.Latitude.Value,
            pharmacy.Longitude.Value,
            route is not null,
            route?.DistanceMeters ?? 0,
            route?.DurationSeconds,
            route?.Coordinates.Select(x => new RepresentativeRoutePointDto(x.Latitude, x.Longitude)).ToList() ?? []);
    }

    public async Task<SupplyOrderDto> ConfirmDeliveryAsync(Guid pharmacyUserId, Guid shipmentId, ConfirmDeliveryRequest request, CancellationToken ct)
    {
        var pharmacy = await db.PharmacyProfiles.AsNoTracking().Include(x => x.AppUser)
            .SingleOrDefaultAsync(x => x.AppUserId == pharmacyUserId, ct)
            ?? throw new KeyNotFoundException("Pharmacy profile was not found.");
        if (!pharmacy.AppUser.IsActive) throw new UnauthorizedAccessException("Pharmacy account is suspended.");
        if (!pharmacy.IsApproved) throw new InvalidOperationException("Pharmacy account is awaiting administration approval.");

        var order = await OrderQuery().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Shipment != null && x.Shipment.Id == shipmentId, ct)
            ?? throw new KeyNotFoundException("Shipment was not found.");
        if (order.PharmacyProfileId != pharmacy.Id) throw new UnauthorizedAccessException();
        if (order.Shipment!.PickupQrToken != request.QrToken.Trim()) throw new InvalidOperationException("Invalid delivery QR token.");
        if (order.Shipment.Status == ShipmentStatuses.Delivered) return MapOrder(order);
        if (order.Shipment.Status != ShipmentStatuses.Arrived)
            throw new InvalidOperationException("لا يمكن تأكيد الاستلام قبل وصول المندوب إلى الصيدلية.");

        var paymentChoice = request.PaymentChoice?.Trim() ?? "None";
        if (paymentChoice is not ("Full" or "Partial" or "None"))
            throw new InvalidOperationException("خيار الدفع عند الاستلام غير صالح.");
        var remainingBeforeDelivery = order.Invoice is null
            ? 0
            : Math.Max(0, order.Invoice.TotalAmount - order.Invoice.PaidAmount);
        var paymentAmount = paymentChoice switch
        {
            "Full" => remainingBeforeDelivery,
            "Partial" => request.PaymentAmount ?? 0,
            _ => 0
        };
        if (paymentChoice == "Partial" && (paymentAmount <= 0 || paymentAmount >= remainingBeforeDelivery))
            throw new InvalidOperationException("الدفعة الجزئية يجب أن تكون أكبر من صفر وأقل من الرصيد المتبقي.");
        if (paymentChoice != "None" && order.Invoice is null)
            throw new InvalidOperationException("لا توجد فاتورة مرتبطة بالشحنة لتسجيل الدفعة.");
        var paymentMethod = request.PaymentMethod?.Trim() ?? SupplyPaymentMethods.CashOnDelivery;
        if (paymentMethod is not (SupplyPaymentMethods.CashOnDelivery or SupplyPaymentMethods.BankTransfer or SupplyPaymentMethods.Credit))
            throw new InvalidOperationException("طريقة الدفع غير صالحة.");

        var now = DateTime.UtcNow;
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
        db.ChangeTracker.Clear();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        foreach (var item in order.Items)
        {
            if (item.BatchAllocations.Count == 0)
                throw new InvalidOperationException("Order batch allocations are missing.");

            foreach (var allocation in item.BatchAllocations)
            {
                var quantity = allocation.ReservedQuantity;
                var batchRows = await db.MedicineBatches
                    .Where(x => x.Id == allocation.MedicineBatchId &&
                                x.QuantityReserved >= quantity &&
                                x.QuantityAvailable >= quantity)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.QuantityReserved, x => x.QuantityReserved - quantity)
                        .SetProperty(x => x.QuantityAvailable, x => x.QuantityAvailable - quantity), ct);
                if (batchRows == 0)
                    throw new InvalidOperationException("Reserved batch quantity is inconsistent.");

                var allocationRows = await db.SupplyOrderItemBatchAllocations
                    .Where(x => x.Id == allocation.Id && x.ReservedQuantity == quantity)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.DeliveredQuantity, quantity)
                        .SetProperty(x => x.ReservedQuantity, 0), ct);
                if (allocationRows == 0)
                    throw new InvalidOperationException("تغيّر تخصيص إحدى الدفعات أثناء التسليم.");

                db.PharmacyInventoryBatches.Add(new PharmacyInventoryBatch
                {
                    PharmacyProfileId = pharmacy.Id,
                    MedicineId = item.MedicineId,
                    SupplyOrderItemBatchAllocationId = allocation.Id,
                    BatchNumber = allocation.MedicineBatch.BatchNumber,
                    Quantity = quantity,
                    UnitCost = allocation.UnitPrice,
                    ExpiryDateUtc = allocation.MedicineBatch.ExpiryDateUtc,
                    ReceivedAtUtc = now
                });
            }

            var itemRows = await db.PharmacySupplyOrderItems
                .Where(x => x.Id == item.Id && x.PharmacySupplyOrderId == order.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.DeliveredQuantity, item.ApprovedQuantity), ct);
            if (itemRows == 0)
                throw new InvalidOperationException("تعذر تحديث بند من بنود الطلب.");

            var nearestExpiry = item.BatchAllocations.Min(x => x.MedicineBatch.ExpiryDateUtc);
            var inventory = await db.InventoryItems.AsNoTracking()
                .SingleOrDefaultAsync(x => x.PharmacyProfileId == pharmacy.Id && x.MedicineId == item.MedicineId, ct);
            if (inventory is null)
            {
                db.InventoryItems.Add(new InventoryItem
                {
                    PharmacyProfileId = pharmacy.Id, MedicineId = item.MedicineId, Quantity = item.ApprovedQuantity,
                    UnitPrice = item.UnitPrice,
                    ExpiryDateUtc = nearestExpiry, LastRestockedAtUtc = now
                });
            }
            else
            {
                await db.InventoryItems.Where(x => x.Id == inventory.Id)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Quantity, x => x.Quantity + item.ApprovedQuantity)
                        .SetProperty(x => x.ExpiryDateUtc, x =>
                            x.ExpiryDateUtc == null || nearestExpiry < x.ExpiryDateUtc
                                ? nearestExpiry
                                : x.ExpiryDateUtc)
                        .SetProperty(x => x.LastRestockedAtUtc, now), ct);
            }
        }

        var orderRows = await db.PharmacySupplyOrders.Where(x => x.Id == order.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, SupplyOrderStatuses.Delivered)
                .SetProperty(x => x.DeliveredAtUtc, now), ct);
        var shipmentRows = await db.DeliveryShipments
            .Where(x => x.Id == shipmentId && x.Status == ShipmentStatuses.Arrived)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, ShipmentStatuses.Delivered)
                .SetProperty(x => x.DeliveredAtUtc, now)
                .SetProperty(x => x.DeliveryProofNote, request.ProofNote?.Trim()), ct);
        if (orderRows == 0 || shipmentRows == 0)
            throw new InvalidOperationException("تغيّرت حالة الطلب أثناء تأكيد الاستلام. حدّث القائمة ثم أعد المحاولة.");

        db.DeliveryTrackingEvents.Add(new DeliveryTrackingEvent
        {
            DeliveryShipmentId = shipmentId,
            ChangedByUserId = pharmacyUserId,
            Status = ShipmentStatuses.Delivered,
            Note = request.ProofNote?.Trim()
        });
        if (order.Invoice is not null && paymentAmount > 0)
        {
            var newPaidAmount = Math.Min(order.Invoice.TotalAmount, order.Invoice.PaidAmount + paymentAmount);
            var fullyPaid = newPaidAmount >= order.Invoice.TotalAmount;
            db.SupplyPayments.Add(new SupplyPayment
            {
                SupplyInvoiceId = order.Invoice.Id,
                Amount = paymentAmount,
                Method = paymentMethod,
                Status = SupplyPaymentStatuses.Paid,
                Note = paymentChoice == "Full"
                    ? "تم تحصيل كامل الرصيد عند استلام الشحنة."
                    : "تم تحصيل دفعة جزئية عند استلام الشحنة.",
                RecordedByUserId = pharmacyUserId,
                PaidAtUtc = now
            });
            await db.SupplyInvoices.Where(x => x.Id == order.Invoice.Id)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(x => x.PaidAmount, newPaidAmount)
                    .SetProperty(x => x.PaymentMethod, paymentMethod)
                    .SetProperty(x => x.PaymentStatus, fullyPaid ? SupplyPaymentStatuses.Paid : SupplyPaymentStatuses.PartiallyPaid)
                    .SetProperty(x => x.Status, fullyPaid ? SupplyInvoiceStatuses.Paid : SupplyInvoiceStatuses.PartiallyPaid)
                    .SetProperty(x => x.PaidAtUtc, fullyPaid ? now : null), ct);
        }
        if (order.Shipment.RepresentativeProfileId is Guid representativeId)
        {
            await db.WarehouseRepresentativeProfiles.Where(x => x.Id == representativeId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsAvailable, true), ct);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        });
        db.ChangeTracker.Clear();
        try
        {
            await notifications.CreateAsync(order.WarehouseProfile.AppUserId, "Delivery", "تم تسليم الشحنة",
                $"أكدت {pharmacy.PharmacyName} استلام الطلب {order.OrderCode}.", order.Id, nameof(PharmacySupplyOrder), ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Order {OrderId} was delivered, but the warehouse notification could not be created.", order.Id);
            db.ChangeTracker.Clear();
        }
        return MapOrder(await FindOrderAsync(order.Id, ct));
    }

    public async Task<SupplyReturnDto> CreateReturnAsync(Guid pharmacyUserId, Guid orderId, CreateSupplyReturnRequest request, CancellationToken ct)
    {
        var reason = request.Reason?.Trim() ?? string.Empty;
        if (reason.Length is < 3 or > 1000)
            throw new InvalidOperationException("سبب الإرجاع يجب أن يكون واضحًا ومن 3 إلى 1000 حرف.");
        var pharmacy = await PharmacyAsync(pharmacyUserId, ct);
        var order = await FindOrderAsync(orderId, ct);
        if (order.PharmacyProfileId != pharmacy.Id || order.Status != SupplyOrderStatuses.Delivered) throw new InvalidOperationException("Only delivered orders can be returned.");
        var item = order.Items.SingleOrDefault(x => x.Id == request.OrderItemId) ?? throw new KeyNotFoundException("Order item was not found.");
        if (request.Quantity <= 0 || request.Quantity > item.DeliveredQuantity) throw new InvalidOperationException("Invalid return quantity.");
        var alreadyRequested = await db.SupplyReturns
            .Where(x => x.PharmacySupplyOrderItemId == item.Id && x.Status != SupplyReturnStatuses.Rejected)
            .SumAsync(x => (int?)x.Quantity, ct) ?? 0;
        if (alreadyRequested + request.Quantity > item.DeliveredQuantity)
            throw new InvalidOperationException("الكمية المطلوبة للإرجاع تتجاوز الكمية المستلمة المتبقية.");
        var pharmacyStock = await db.InventoryItems.AsNoTracking()
            .Where(x => x.PharmacyProfileId == pharmacy.Id && x.MedicineId == item.MedicineId)
            .Select(x => (int?)x.Quantity)
            .SingleOrDefaultAsync(ct) ?? 0;
        if (pharmacyStock < request.Quantity)
            throw new InvalidOperationException("مخزون الصيدلية الحالي لا يكفي لإرجاع هذه الكمية.");
        var entity = new SupplyReturn { PharmacySupplyOrderId = order.Id, PharmacySupplyOrderItemId = item.Id, Quantity = request.Quantity, Reason = reason };
        var remainingReturnQuantity = request.Quantity;
        foreach (var allocation in item.BatchAllocations.OrderBy(x => x.MedicineBatch.ExpiryDateUtc))
        {
            var alreadyAllocated = await db.SupplyReturnBatchAllocations
                .Where(x => x.SupplyOrderItemBatchAllocationId == allocation.Id &&
                            x.SupplyReturn.Status != SupplyReturnStatuses.Rejected)
                .SumAsync(x => (int?)x.Quantity, ct) ?? 0;
            var available = Math.Max(0, allocation.DeliveredQuantity - alreadyAllocated);
            var quantity = Math.Min(remainingReturnQuantity, available);
            if (quantity <= 0) continue;
            entity.BatchAllocations.Add(new SupplyReturnBatchAllocation
            {
                SupplyOrderItemBatchAllocationId = allocation.Id,
                Quantity = quantity
            });
            remainingReturnQuantity -= quantity;
            if (remainingReturnQuantity == 0) break;
        }
        if (remainingReturnQuantity > 0)
            throw new InvalidOperationException("لا يوجد توزيع دفعات مستلمة يغطي كمية المرتجع المطلوبة.");
        db.SupplyReturns.Add(entity);
        await db.SaveChangesAsync(ct);
        try
        {
            await notifications.CreateAsync(order.WarehouseProfile.AppUserId, "SupplyReturn", "طلب مرتجع جديد",
                $"أرسلت {pharmacy.PharmacyName} طلب مرتجع للطلب {order.OrderCode}.", entity.Id, nameof(SupplyReturn), ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Return {ReturnId} was created, but the warehouse notification failed.", entity.Id);
            db.ChangeTracker.Clear();
        }
        return MapReturn(entity, order, item);
    }

    public async Task<IReadOnlyList<SupplyReturnDto>> GetReturnsAsync(Guid userId, string role, CancellationToken ct)
    {
        var source = db.SupplyReturns.AsNoTracking()
            .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.PharmacyProfile)
            .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.WarehouseProfile)
            .Include(x => x.PharmacySupplyOrderItem).ThenInclude(x => x.Medicine)
            .Include(x => x.BatchAllocations).ThenInclude(x => x.SupplyOrderItemBatchAllocation).ThenInclude(x => x.MedicineBatch)
            .AsQueryable();
        source = role == ApplicationRoles.Warehouse
            ? source.Where(x => x.PharmacySupplyOrder.WarehouseProfile.AppUserId == userId)
            : role == ApplicationRoles.Pharmacy
                ? source.Where(x => x.PharmacySupplyOrder.PharmacyProfile.AppUserId == userId)
                : role == ApplicationRoles.Admin ? source : throw new UnauthorizedAccessException();
        return (await source.AsSplitQuery().OrderByDescending(x => x.CreatedAtUtc).Take(200).ToListAsync(ct))
            .Select(x => MapReturn(x, x.PharmacySupplyOrder, x.PharmacySupplyOrderItem)).ToList();
    }

    public async Task<SupplyReturnDto> ReviewReturnAsync(Guid warehouseUserId, Guid returnId, ReviewSupplyReturnRequest request, CancellationToken ct)
    {
        var warehouse = await WarehouseAsync(warehouseUserId, ct);
        var entity = await db.SupplyReturns.Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.PharmacyProfile)
            .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.WarehouseProfile)
            .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.Invoice).ThenInclude(x => x!.Payments)
            .Include(x => x.PharmacySupplyOrderItem).ThenInclude(x => x.Medicine)
            .Include(x => x.BatchAllocations).ThenInclude(x => x.SupplyOrderItemBatchAllocation).ThenInclude(x => x.MedicineBatch)
            .SingleOrDefaultAsync(x => x.Id == returnId && x.PharmacySupplyOrder.WarehouseProfileId == warehouse.Id, ct)
            ?? throw new KeyNotFoundException("Return was not found.");
        var allowedNextStatuses = entity.Status switch
        {
            SupplyReturnStatuses.Requested => new[] { SupplyReturnStatuses.Approved, SupplyReturnStatuses.Rejected },
            SupplyReturnStatuses.Approved => new[] { SupplyReturnStatuses.Collected },
            SupplyReturnStatuses.Collected => new[] { SupplyReturnStatuses.Completed },
            _ => []
        };
        if (!allowedNextStatuses.Contains(request.Status))
            throw new InvalidOperationException("انتقال حالة المرتجع غير مسموح. حدّث القائمة ثم اتبع خطوات المعالجة بالترتيب.");
        var reviewNote = request.Note?.Trim();
        if (request.Status == SupplyReturnStatuses.Rejected && string.IsNullOrWhiteSpace(reviewNote))
            throw new InvalidOperationException("سبب رفض المرتجع مطلوب.");

        if (request.Status == SupplyReturnStatuses.Completed)
        {
            var strategy = db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync(ct);
                var item = entity.PharmacySupplyOrderItem;
                if (entity.BatchAllocations.Count == 0)
                    throw new InvalidOperationException("لا يمكن إعادة الكمية لأن توزيع دفعات التوريد غير معروف.");

                // Reserve the state transition atomically.  The inventory and batch updates below
                // use ExecuteUpdate, so saving the previously tracked return afterwards can make EF
                // treat a perfectly valid settlement as a stale graph.  Keeping every settlement
                // update set-based also makes a double click/retry harmless.
                var returnRows = await db.SupplyReturns
                    .Where(x => x.Id == entity.Id &&
                                x.PharmacySupplyOrder.WarehouseProfileId == warehouse.Id &&
                                x.Status == SupplyReturnStatuses.Collected)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Status, SupplyReturnStatuses.Completed)
                        .SetProperty(x => x.ReviewNote, reviewNote), ct);
                if (returnRows == 0)
                    throw new InvalidOperationException("تمت معالجة المرتجع أو تغيّرت حالته. حدّث القائمة للتحقق من النتيجة الحالية.");

                var inventoryRows = await db.InventoryItems
                    .Where(x => x.PharmacyProfileId == entity.PharmacySupplyOrder.PharmacyProfileId &&
                                x.MedicineId == item.MedicineId && x.Quantity >= entity.Quantity)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Quantity, x => x.Quantity - entity.Quantity)
                        .SetProperty(x => x.IsAvailable, x => x.Quantity - entity.Quantity > 0), ct);
                if (inventoryRows == 0)
                    throw new InvalidOperationException("مخزون الصيدلية لم يعد يحتوي الكمية المطلوبة لإكمال المرتجع.");

                foreach (var returnAllocation in entity.BatchAllocations)
                {
                    var batchId = returnAllocation.SupplyOrderItemBatchAllocation.MedicineBatchId;
                    var quantity = returnAllocation.Quantity;
                    var batchRows = await db.MedicineBatches
                        .Where(x => x.Id == batchId && x.WarehouseProfileId == warehouse.Id)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.QuantityAvailable, x => x.QuantityAvailable + quantity), ct);
                    if (batchRows == 0)
                        throw new InvalidOperationException("تعذر العثور على إحدى دفعات المستودع المرتبطة بالمرتجع.");

                    var pharmacyBatchRows = await db.PharmacyInventoryBatches
                        .Where(x => x.SupplyOrderItemBatchAllocationId ==
                                        returnAllocation.SupplyOrderItemBatchAllocationId &&
                                    x.PharmacyProfileId == entity.PharmacySupplyOrder.PharmacyProfileId &&
                                    x.Quantity >= quantity)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.Quantity, x => x.Quantity - quantity), ct);
                    if (pharmacyBatchRows == 0)
                        throw new InvalidOperationException(
                            "رصيد دفعة الصيدلية لا يغطي كمية المرتجع المطلوبة.");
                }

                var invoice = entity.PharmacySupplyOrder.Invoice;
                if (invoice is not null && invoice.Status != SupplyInvoiceStatuses.Cancelled)
                {
                    var refundAmount = Math.Min(item.UnitPrice * entity.Quantity, invoice.TotalAmount);
                    var cashRefund = Math.Min(invoice.PaidAmount, refundAmount);
                    var subtotal = Math.Max(0, invoice.Subtotal - refundAmount);
                    var totalAmount = Math.Max(0, invoice.TotalAmount - refundAmount);
                    var paidAmount = Math.Max(0, invoice.PaidAmount - cashRefund);
                    var remaining = Math.Max(0, totalAmount - paidAmount);
                    var paymentStatus = remaining == 0
                        ? SupplyPaymentStatuses.Paid
                        : paidAmount > 0 ? SupplyPaymentStatuses.PartiallyPaid : SupplyPaymentStatuses.Unpaid;
                    var invoiceStatus = remaining == 0
                        ? SupplyInvoiceStatuses.Paid
                        : paidAmount > 0 ? SupplyInvoiceStatuses.PartiallyPaid : SupplyInvoiceStatuses.Issued;
                    var paidAtUtc = remaining == 0 ? DateTime.UtcNow : (DateTime?)null;

                    var invoiceRows = await db.SupplyInvoices
                        .Where(x => x.Id == invoice.Id && x.Status != SupplyInvoiceStatuses.Cancelled)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(x => x.Subtotal, subtotal)
                            .SetProperty(x => x.TotalAmount, totalAmount)
                            .SetProperty(x => x.PaidAmount, paidAmount)
                            .SetProperty(x => x.PaymentStatus, paymentStatus)
                            .SetProperty(x => x.Status, invoiceStatus)
                            .SetProperty(x => x.PaidAtUtc, paidAtUtc), ct);
                    if (invoiceRows == 0)
                        throw new InvalidOperationException("تغيّرت الفاتورة أثناء تسوية المرتجع. حدّث القائمة ثم أعد المحاولة.");

                    if (cashRefund > 0)
                    {
                        db.SupplyPayments.Add(new SupplyPayment
                        {
                            SupplyInvoiceId = invoice.Id,
                            Amount = -cashRefund,
                            Method = "ReturnSettlement",
                            Status = SupplyPaymentStatuses.Paid,
                            ReferenceNumber = $"RET-{entity.Id.ToString()[..8].ToUpperInvariant()}",
                            Note = $"رد قيمة مرتجع {entity.Quantity} × {item.Medicine.Name}",
                            RecordedByUserId = warehouseUserId,
                            PaidAtUtc = DateTime.UtcNow
                        });
                    }
                }

                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            });

            // Keep the response DTO in sync without scheduling another tracked UPDATE when the
            // notification service saves its new row using the same scoped DbContext.
            entity.Status = SupplyReturnStatuses.Completed;
            entity.ReviewNote = reviewNote;
            db.Entry(entity).State = EntityState.Unchanged;
        }
        else
        {
            entity.Status = request.Status;
            entity.ReviewNote = reviewNote;
            await db.SaveChangesAsync(ct);
        }
        await notifications.CreateAsync(entity.PharmacySupplyOrder.PharmacyProfile.AppUserId, "SupplyReturn", "تحديث طلب المرتجع",
            $"حالة المرتجع أصبحت {request.Status}.", entity.Id, nameof(SupplyReturn), ct);
        return MapReturn(entity, entity.PharmacySupplyOrder, entity.PharmacySupplyOrderItem);
    }

    public async Task<MedicineRecallDto> CreateRecallAsync(Guid warehouseUserId, CreateMedicineRecallRequest request, CancellationToken ct)
    {
        var warehouse = await WarehouseAsync(warehouseUserId, ct);
        var batch = await db.MedicineBatches.Include(x => x.Medicine)
            .SingleOrDefaultAsync(x => x.Id == request.MedicineBatchId && x.WarehouseProfileId == warehouse.Id, ct)
            ?? throw new KeyNotFoundException("Batch was not found.");
        var hasActiveRecall = await db.MedicineRecalls.AsNoTracking()
            .AnyAsync(x => x.MedicineBatchId == batch.Id && x.Status != "Completed" && x.Status != "Cancelled", ct);
        if (hasActiveRecall)
            throw new InvalidOperationException("يوجد استدعاء فعّال لهذه الدفعة مسبقاً.");
        batch.IsActive = false;
        var recall = new MedicineRecall { WarehouseProfileId = warehouse.Id, MedicineBatchId = batch.Id, Reason = request.Reason.Trim(), Severity = request.Severity.Trim() };
        db.MedicineRecalls.Add(recall);
        var pharmacyUsers = await db.SupplyOrderItemBatchAllocations
            .Where(x => x.MedicineBatchId == batch.Id && x.DeliveredQuantity > 0)
            .Select(x => x.PharmacySupplyOrderItem.PharmacySupplyOrder.PharmacyProfile.AppUserId)
            .Distinct().ToListAsync(ct);
        await db.SaveChangesAsync(ct);
        foreach (var pharmacyUser in pharmacyUsers)
        {
            try
            {
                await notifications.CreateAsync(pharmacyUser, "MedicineRecall", "تنبيه استدعاء دفعة دوائية",
                    $"تم استدعاء دفعة {batch.BatchNumber} من {batch.Medicine.Name}: {recall.Reason}", recall.Id, nameof(MedicineRecall), ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Recall {RecallId} was created, but notifying pharmacy user {UserId} failed.", recall.Id, pharmacyUser);
                db.ChangeTracker.Clear();
            }
        }
        return MapRecall(recall, batch);
    }

    public async Task<IReadOnlyList<MedicineRecallDto>> GetRecallsAsync(Guid userId, string role, CancellationToken ct)
    {
        var source = db.MedicineRecalls.AsNoTracking().Include(x => x.MedicineBatch).ThenInclude(x => x.Medicine).AsQueryable();
        if (role == ApplicationRoles.Warehouse)
            source = source.Where(x => x.WarehouseProfile.AppUserId == userId);
        else if (role == ApplicationRoles.Pharmacy)
        {
            var pharmacy = await PharmacyAsync(userId, ct);
            var deliveredBatchIds = db.SupplyOrderItemBatchAllocations
                .Where(x => x.PharmacySupplyOrderItem.PharmacySupplyOrder.PharmacyProfileId == pharmacy.Id &&
                            x.DeliveredQuantity > 0)
                .Select(x => x.MedicineBatchId);
            source = source.Where(x => deliveredBatchIds.Contains(x.MedicineBatchId));
        }
        else if (role != ApplicationRoles.Admin) throw new UnauthorizedAccessException();
        return (await source.OrderByDescending(x => x.InitiatedAtUtc).Take(200).ToListAsync(ct)).Select(x => MapRecall(x, x.MedicineBatch)).ToList();
    }

    public async Task<IReadOnlyList<RestockSuggestionDto>> GetRestockSuggestionsAsync(Guid pharmacyUserId, CancellationToken ct)
    {
        var pharmacy = await PharmacyAsync(pharmacyUserId, ct);
        var inventory = await db.InventoryItems.AsNoTracking().Include(x => x.Medicine)
            .Where(x => x.PharmacyProfileId == pharmacy.Id && x.Quantity <= x.LowStockThreshold).ToListAsync(ct);
        if (inventory.Count == 0) return [];
        var medicineIds = inventory.Select(x => x.MedicineId).Distinct().ToList();
        var candidates = await db.MedicineBatches.AsNoTracking().Include(x => x.WarehouseProfile)
            .Where(x => medicineIds.Contains(x.MedicineId) && x.IsActive && x.ExpiryDateUtc > DateTime.UtcNow &&
                        x.QuantityAvailable > x.QuantityReserved && x.WarehouseProfile.IsApproved && x.WarehouseProfile.AppUser.IsActive)
            .OrderBy(x => x.WholesalePrice).ThenBy(x => x.ExpiryDateUtc).ToListAsync(ct);
        var bestByMedicine = candidates.GroupBy(x => x.MedicineId).ToDictionary(x => x.Key, x => x.First());
        var output = new List<RestockSuggestionDto>();
        foreach (var item in inventory)
        {
            bestByMedicine.TryGetValue(item.MedicineId, out var best);
            output.Add(new RestockSuggestionDto(item.MedicineId, item.Medicine.Name, item.Quantity, item.LowStockThreshold,
                Math.Max(item.LowStockThreshold * 3 - item.Quantity, 1), best?.WarehouseProfileId, best?.WarehouseProfile.WarehouseName, best?.WholesalePrice));
        }
        return output;
    }

    private IQueryable<PharmacySupplyOrder> OrderQuery() => db.PharmacySupplyOrders
        .AsNoTracking()
        .AsSplitQuery()
        .Include(x => x.PharmacyProfile).ThenInclude(x => x.AppUser)
        .Include(x => x.WarehouseProfile).ThenInclude(x => x.AppUser)
        .Include(x => x.Items).ThenInclude(x => x.Medicine)
        .Include(x => x.Items).ThenInclude(x => x.MedicineBatch)
        .Include(x => x.Items).ThenInclude(x => x.BatchAllocations).ThenInclude(x => x.MedicineBatch)
        .Include(x => x.Shipment).ThenInclude(x => x!.RepresentativeProfile).ThenInclude(x => x!.AppUser)
        .Include(x => x.Shipment).ThenInclude(x => x!.TrackingEvents)
        .Include(x => x.Invoice).ThenInclude(x => x!.Payments);

    private IQueryable<SupplyInvoice> InvoiceQuery() => db.SupplyInvoices
        .AsSplitQuery()
        .Include(x => x.Payments)
        .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.Items).ThenInclude(x => x.Medicine)
        .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.Items).ThenInclude(x => x.MedicineBatch)
        .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.Items).ThenInclude(x => x.BatchAllocations).ThenInclude(x => x.MedicineBatch)
        .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.PharmacyProfile).ThenInclude(x => x.AppUser)
        .Include(x => x.PharmacySupplyOrder).ThenInclude(x => x.WarehouseProfile).ThenInclude(x => x.AppUser);

    private Task<PharmacySupplyOrder> FindOrderAsync(Guid id, CancellationToken ct) =>
        OrderQuery().SingleOrDefaultAsync(x => x.Id == id, ct).ContinueWith(x => x.Result ?? throw new KeyNotFoundException("Supply order was not found."), ct);

    private Task<PharmacySupplyOrder> FindOrderByShipmentAsync(Guid shipmentId, CancellationToken ct) =>
        OrderQuery().SingleOrDefaultAsync(x => x.Shipment != null && x.Shipment.Id == shipmentId, ct)
            .ContinueWith(x => x.Result ?? throw new KeyNotFoundException("Shipment was not found."), ct);

    private Task<WarehouseProfile> WarehouseAsync(Guid userId, CancellationToken ct) =>
        db.WarehouseProfiles.Include(x => x.AppUser).SingleOrDefaultAsync(x => x.AppUserId == userId, ct)
            .ContinueWith(x =>
            {
                var warehouse = x.Result ?? throw new KeyNotFoundException("Warehouse profile was not found.");
                if (!warehouse.AppUser.IsActive) throw new UnauthorizedAccessException("Warehouse account is suspended.");
                if (!warehouse.IsApproved) throw new InvalidOperationException("Warehouse account is awaiting administration approval.");
                return warehouse;
            }, ct);

    private Task<PharmacyProfile> PharmacyAsync(Guid userId, CancellationToken ct) =>
        db.PharmacyProfiles.Include(x => x.AppUser).SingleOrDefaultAsync(x => x.AppUserId == userId, ct)
            .ContinueWith(x =>
            {
                var pharmacy = x.Result ?? throw new KeyNotFoundException("Pharmacy profile was not found.");
                if (!pharmacy.AppUser.IsActive) throw new UnauthorizedAccessException("Pharmacy account is suspended.");
                if (!pharmacy.IsApproved) throw new InvalidOperationException("Pharmacy account is awaiting administration approval.");
                return pharmacy;
            }, ct);

    private Task<WarehouseRepresentativeProfile> RepresentativeAsync(Guid userId, CancellationToken ct) =>
        db.WarehouseRepresentativeProfiles.Include(x => x.AppUser).Include(x => x.WarehouseProfile)
            .SingleOrDefaultAsync(x => x.AppUserId == userId, ct)
            .ContinueWith(x =>
            {
                var representative = x.Result ?? throw new KeyNotFoundException("Representative profile was not found.");
                if (!representative.AppUser.IsActive) throw new UnauthorizedAccessException("Representative account is suspended.");
                if (!representative.IsEnabled) throw new UnauthorizedAccessException("Representative access is disabled by the warehouse.");
                if (!representative.WarehouseProfile.IsApproved) throw new InvalidOperationException("The related warehouse is not approved.");
                return representative;
            }, ct);

    private async Task NotifyPharmacy(PharmacySupplyOrder order, string message, CancellationToken ct) =>
        await notifications.CreateAsync(order.PharmacyProfile.AppUserId, "SupplyOrder", "تحديث طلب التوريد", message, order.Id, nameof(PharmacySupplyOrder), ct);

    private static void ReleaseReservations(PharmacySupplyOrder order)
    {
        foreach (var allocation in order.Items.SelectMany(x => x.BatchAllocations))
            allocation.MedicineBatch.QuantityReserved = Math.Max(
                0,
                allocation.MedicineBatch.QuantityReserved - allocation.ReservedQuantity);
    }

    private static MedicineBatchDto MapBatch(MedicineBatch x)
    {
        var sellable = Math.Max(0, x.QuantityAvailable - x.QuantityReserved);
        var health = !x.IsActive ? "Inactive" : x.ExpiryDateUtc <= DateTime.UtcNow ? "Expired"
            : x.ExpiryDateUtc <= DateTime.UtcNow.AddDays(90) ? "Expiring" : sellable <= 10 ? "LowStock" : "Healthy";
        return new(x.Id, x.MedicineId, x.Medicine.Name, x.BatchNumber, x.QuantityAvailable, x.QuantityReserved,
            sellable, x.PurchasePrice, x.WholesalePrice, x.ProductionDateUtc, x.ExpiryDateUtc, x.StorageLocation, x.IsActive, health);
    }

    private static SupplyOrderDto MapOrder(PharmacySupplyOrder x) => new(
        x.Id, x.OrderCode, x.Status, x.PharmacyProfile.PharmacyName, x.WarehouseProfile.WarehouseName,
        x.PharmacyProfile.AppUser.PhoneNumber, x.PharmacyProfile.City, x.PharmacyProfile.Area,
        x.PharmacyProfile.Address, x.PharmacyProfile.Latitude, x.PharmacyProfile.Longitude,
        x.Subtotal, x.DeliveryFee, x.TotalAmount, x.CreatedAtUtc,
        x.Items.Select(i => new SupplyOrderItemDto(
            i.Id,
            i.MedicineId,
            i.Medicine.Name,
            i.BatchAllocations.Count == 0
                ? i.MedicineBatch?.BatchNumber
                : string.Join("، ", i.BatchAllocations.Select(a => a.MedicineBatch.BatchNumber)),
            i.RequestedQuantity,
            i.ApprovedQuantity,
            i.DeliveredQuantity,
            i.UnitPrice,
            i.BatchAllocations.Select(a => new SupplyOrderBatchAllocationDto(
                a.Id,
                a.MedicineBatchId,
                a.MedicineBatch.BatchNumber,
                a.ReservedQuantity,
                a.DeliveredQuantity,
                a.UnitPrice,
                a.MedicineBatch.ExpiryDateUtc,
                a.MedicineBatch.StorageLocation)).ToList())).ToList(),
        x.Shipment is null ? null : new ShipmentDto(x.Shipment.Id, x.Shipment.ShipmentCode, x.Shipment.Status,
            x.Shipment.RepresentativeProfileId, x.Shipment.RepresentativeProfile?.AppUser.FullName, x.Shipment.PickupQrToken,
            x.Shipment.DispatchedAtUtc, x.Shipment.DeliveredAtUtc,
            x.Shipment.TrackingEvents.OrderBy(e => e.CreatedAtUtc)
                .Select(e => new TrackingEventDto(e.Status, e.Note, e.Latitude, e.Longitude, e.CreatedAtUtc)).ToList()),
        x.Invoice is null ? null : MapInvoice(x.Invoice));

    private static RepresentativeDto MapRepresentative(
        WarehouseRepresentativeProfile representative,
        int activeDeliveries,
        int completedDeliveries,
        bool isOnShift)
    {
        var workingDays = (representative.WorkingDays ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => int.TryParse(x, out var day) ? day : -1)
            .Where(x => x is >= 0 and <= 6)
            .Distinct()
            .Order()
            .ToList();
        var operationallyAvailable = representative.IsEnabled &&
                                     representative.AppUser.IsActive &&
                                     representative.IsAvailable &&
                                     isOnShift &&
                                     activeDeliveries == 0;
        return new RepresentativeDto(
            representative.Id,
            representative.AppUserId,
            representative.AppUser.FullName,
            representative.AppUser.Email ?? string.Empty,
            representative.EmployeeCode,
            representative.VehiclePlateNumber,
            representative.IsEnabled,
            representative.AppUser.IsActive,
            operationallyAvailable,
            isOnShift,
            workingDays,
            representative.ShiftStart,
            representative.ShiftEnd,
            representative.AvailabilityNote,
            activeDeliveries,
            completedDeliveries);
    }

    private static bool IsOnShift(WarehouseRepresentativeProfile representative, DateTime localNow)
    {
        if (!representative.IsEnabled) return false;
        var days = (representative.WorkingDays ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (!days.Contains(((int)localNow.DayOfWeek).ToString())) return false;
        if (representative.ShiftStart is null || representative.ShiftEnd is null) return true;
        var now = TimeOnly.FromDateTime(localNow);
        var start = representative.ShiftStart.Value;
        var end = representative.ShiftEnd.Value;
        return start < end
            ? now >= start && now <= end
            : now >= start || now <= end;
    }

    private static SupplyInvoice CreateInvoice(PharmacySupplyOrder order) => new()
    {
        PharmacySupplyOrderId = order.Id,
        InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999)}",
        Status = SupplyInvoiceStatuses.Issued,
        PaymentStatus = SupplyPaymentStatuses.Unpaid,
        PaymentMethod = SupplyPaymentMethods.CashOnDelivery,
        Subtotal = order.Subtotal,
        DeliveryFee = order.DeliveryFee,
        TotalAmount = order.TotalAmount,
        DueAtUtc = DateTime.UtcNow.AddDays(7)
    };

    private async Task EnsureMissingInvoicesAsync(Guid userId, string role, CancellationToken ct)
    {
        var eligible = db.PharmacySupplyOrders
            .Where(x => x.Status != SupplyOrderStatuses.Submitted &&
                        x.Status != SupplyOrderStatuses.Rejected &&
                        x.Status != SupplyOrderStatuses.Cancelled &&
                        x.Invoice == null);
        if (role == ApplicationRoles.Warehouse)
            eligible = eligible.Where(x => x.WarehouseProfile.AppUserId == userId);
        else if (role == ApplicationRoles.Pharmacy)
            eligible = eligible.Where(x => x.PharmacyProfile.AppUserId == userId);
        else if (role != ApplicationRoles.Admin)
            throw new UnauthorizedAccessException();
        var orders = await eligible.Take(200).ToListAsync(ct);
        foreach (var order in orders) order.Invoice = CreateInvoice(order);
        if (orders.Count > 0) await db.SaveChangesAsync(ct);
    }

    private static void EnsureInvoiceAccess(SupplyInvoice invoice, Guid userId, string role)
    {
        var allowed = role == ApplicationRoles.Admin ||
                      role == ApplicationRoles.Warehouse &&
                      invoice.PharmacySupplyOrder.WarehouseProfile.AppUserId == userId ||
                      role == ApplicationRoles.Pharmacy &&
                      invoice.PharmacySupplyOrder.PharmacyProfile.AppUserId == userId;
        if (!allowed) throw new UnauthorizedAccessException();
    }

    private static SupplyInvoiceDto MapInvoice(SupplyInvoice invoice) => new(
        invoice.Id,
        invoice.PharmacySupplyOrderId,
        invoice.InvoiceNumber,
        invoice.PharmacySupplyOrder.OrderCode,
        invoice.PharmacySupplyOrder.PharmacyProfile.PharmacyName,
        invoice.PharmacySupplyOrder.WarehouseProfile.WarehouseName,
        invoice.Status,
        invoice.PaymentStatus,
        invoice.PaymentMethod,
        invoice.Subtotal,
        invoice.DeliveryFee,
        invoice.DiscountAmount,
        invoice.TaxAmount,
        invoice.TotalAmount,
        invoice.PaidAmount,
        Math.Max(0, invoice.TotalAmount - invoice.PaidAmount),
        invoice.IssuedAtUtc,
        invoice.DueAtUtc,
        invoice.PaidAtUtc,
        invoice.WarehouseNote,
        invoice.Payments.OrderByDescending(x => x.PaidAtUtc)
            .Select(x => new SupplyPaymentDto(
                x.Id, x.Amount, x.Method, x.Status,
                x.ReferenceNumber, x.Note, x.PaidAtUtc))
            .ToList(),
        invoice.PharmacySupplyOrder.Items
            .Select(x => new SupplyInvoiceItemDto(
                x.Medicine.Name,
                x.BatchAllocations.Count == 0
                    ? x.MedicineBatch == null ? null : x.MedicineBatch.BatchNumber
                    : string.Join("، ", x.BatchAllocations.Select(a => a.MedicineBatch.BatchNumber)),
                x.ApprovedQuantity,
                x.UnitPrice,
                x.ApprovedQuantity * x.UnitPrice))
            .ToList());

    private static SupplyReturnDto MapReturn(SupplyReturn x, PharmacySupplyOrder order, PharmacySupplyOrderItem item) =>
        new(x.Id, item.Id, order.OrderCode, order.PharmacyProfile.PharmacyName, order.WarehouseProfile.WarehouseName,
            item.Medicine.Name, x.Quantity, item.UnitPrice, item.UnitPrice * x.Quantity,
            x.Reason, x.Status, x.ReviewNote, x.CreatedAtUtc);

    private static MedicineRecallDto MapRecall(MedicineRecall x, MedicineBatch batch) =>
        new(x.Id, batch.Id, batch.BatchNumber, batch.Medicine.Name, x.Reason, x.Severity, x.Status, x.InitiatedAtUtc);

    private static double? DistanceKm(double? lat1, double? lon1, double? lat2, double? lon2)
    {
        if (lat1 is null || lon1 is null || lat2 is null || lon2 is null) return null;
        const double radius = 6371;
        var dLat = (lat2.Value - lat1.Value) * Math.PI / 180;
        var dLon = (lon2.Value - lon1.Value) * Math.PI / 180;
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1.Value * Math.PI / 180) * Math.Cos(lat2.Value * Math.PI / 180) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return Math.Round(radius * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a)), 1);
    }
}
