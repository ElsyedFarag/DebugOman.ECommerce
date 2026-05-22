using DebugOman.Application.Interfaces;
using DebugOman.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DebugOman.Infrastructure.BackgroundJobs
{
    public class LowStockCheckService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<LowStockCheckService> _logger;

        public LowStockCheckService(
            IServiceScopeFactory scopeFactory,
            ILogger<LowStockCheckService> logger)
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
                    await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
                    await CheckLowStockAsync();
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in LowStockCheckService");
                }
            }
        }

        private async Task CheckLowStockAsync()
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var inventoryNotificationService = scope.ServiceProvider.GetRequiredService<IInventoryNotificationService>();

            var lowStockItems = await dbContext.Inventories
                .Include(i => i.Product)
                .Where(i => (i.Quantity - i.ReservedQuantity) <= i.MinimumStockThreshold
                         && (i.Quantity - i.ReservedQuantity) > 0)
                .ToListAsync();

            if (lowStockItems.Any())
            {
                await inventoryNotificationService.NotifyBulkLowStockAsync(lowStockItems);
                _logger.LogWarning("Low stock check: {Count} products below threshold", lowStockItems.Count);
            }

            var outOfStockItems = await dbContext.Inventories
                .Include(i => i.Product)
                .Where(i => (i.Quantity - i.ReservedQuantity) <= 0)
                .ToListAsync();

            foreach (var inventory in outOfStockItems)
            {
                await inventoryNotificationService.NotifyOutOfStockAsync(inventory);
            }

            if (outOfStockItems.Any())
                _logger.LogWarning("Out of stock check: {Count} products out of stock", outOfStockItems.Count);
        }
    }
}