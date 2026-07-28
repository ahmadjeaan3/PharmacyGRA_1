using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Api.Infrastructure;

public sealed class PrescriptionMaintenanceWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<PrescriptionMaintenanceWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessAsync(stoppingToken);
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                    break;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Prescription maintenance cycle failed.");
            }
        }
    }

    private async Task ProcessAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PharmacyDbContext>();
        var now = DateTime.UtcNow;

        var expiredOrders = await db.PrescriptionOrders
            .Include(order => order.Items)
            .Where(order => order.Status == PrescriptionOrderStatuses.Reserved &&
                order.ReservedUntilUtc <= now)
            .ToListAsync(cancellationToken);

        foreach (var order in expiredOrders)
        {
            foreach (var item in order.Items.Where(item =>
                         item.MedicineId.HasValue && item.ReservedQuantity > 0))
            {
                var inventory = await db.InventoryItems.FirstOrDefaultAsync(entry =>
                    entry.PharmacyProfileId == order.PharmacyProfileId &&
                    entry.MedicineId == item.MedicineId, cancellationToken);
                if (inventory is not null)
                {
                    inventory.Quantity += item.ReservedQuantity;
                    inventory.IsAvailable = true;
                }
                item.ReservedQuantity = 0;
            }

            order.Status = PrescriptionOrderStatuses.Expired;
            order.UpdatedAtUtc = now;
            AddNotification(db, order.UserId, order.Id, "PrescriptionReservationExpired",
                "انتهاء حجز الوصفة", "انتهت مدة الحجز وأُعيدت الكمية إلى مخزون الصيدلية.", now);
        }

        var today = DateOnly.FromDateTime(now);
        var reminders = await db.MedicationReminders
            .Where(reminder => reminder.IsActive && reminder.StartDate <= today)
            .ToListAsync(cancellationToken);

        foreach (var reminder in reminders)
        {
            if (reminder.EndDate.HasValue && reminder.EndDate.Value < today)
            {
                reminder.IsActive = false;
                continue;
            }

            var scheduledToday = now.Date.Add(reminder.ReminderTime.ToTimeSpan());
            if (now >= scheduledToday &&
                (!reminder.LastDoseReminderAtUtc.HasValue ||
                 reminder.LastDoseReminderAtUtc.Value.Date < now.Date))
            {
                AddNotification(db, reminder.UserId, reminder.PrescriptionOrderId,
                    "MedicationDoseReminder", "تذكير الجرعة",
                    $"حان موعد جرعة {reminder.MedicineName}: {reminder.DosageInstructions}", now);
                reminder.LastDoseReminderAtUtc = now;
            }

            if (reminder.RefillDueAtUtc.HasValue &&
                now >= reminder.RefillDueAtUtc.Value &&
                !reminder.RefillNotificationSentAtUtc.HasValue)
            {
                AddNotification(db, reminder.UserId, reminder.PrescriptionOrderId,
                    "MedicationRefillReminder", "تذكير إعادة التعبئة",
                    $"قد تحتاج إلى إعادة تعبئة دواء {reminder.MedicineName}.", now);
                reminder.RefillNotificationSentAtUtc = now;
            }
        }

        if (db.ChangeTracker.HasChanges())
            await db.SaveChangesAsync(cancellationToken);
    }

    private static void AddNotification(
        PharmacyDbContext db, Guid userId, Guid orderId, string type,
        string title, string message, DateTime now)
    {
        db.Notifications.Add(new Notification
        {
            UserId = userId,
            Type = type,
            Title = title,
            Message = message,
            RelatedEntityType = "PrescriptionOrder",
            RelatedEntityId = orderId,
            CreatedAtUtc = now
        });
    }
}
