using DebugOman.Application.Interfaces;
using DebugOman.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DebugOman.Infrastructure.BackgroundJobs
{
    public class ExpiredReservationsCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ExpiredReservationsCleanupService> _logger;

        public ExpiredReservationsCleanupService(
            IServiceScopeFactory scopeFactory,
            ILogger<ExpiredReservationsCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
                    await CleanupExpiredReservations();
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in ExpiredReservationsCleanupService");
                }
            }
        }

        private async Task CleanupExpiredReservations()
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var inventoryNotificationService = scope.ServiceProvider
                .GetRequiredService<IInventoryNotificationService>(); // ✅

            var expiredReservations = await dbContext.InventoryReservations
                .Include(r => r.Product)
                .Where(r => !r.IsReleased && r.ExpiryDate < DateTime.UtcNow)
                .ToListAsync();

            foreach (var reservation in expiredReservations)
            {
                var inventory = await dbContext.Inventories
                    .Include(i => i.Product)
                    .FirstOrDefaultAsync(i => i.ProductId == reservation.ProductId);

                if (inventory != null)
                    inventory.ReleaseReservation(reservation.Quantity);

                reservation.Release();

                // ✅ إشعار انتهاء الحجز
                try
                {
                    await inventoryNotificationService
                        .NotifyReservationExpiredAsync(reservation, "system");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send expiry notification for ReservationId {Id}", reservation.Id);
                }
            }

            if (expiredReservations.Any())
            {
                await dbContext.SaveChangesAsync();
                _logger.LogInformation("Cleaned up {Count} expired reservations", expiredReservations.Count);
            }
        }
    }
}