using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface IInventoryNotificationService
    {
        // ==================== Low Stock ====================

        Task NotifyLowStockAsync(Inventory inventory);

        Task NotifyBulkLowStockAsync(IEnumerable<Inventory> inventories);

        // ==================== Out of Stock ====================

        Task NotifyOutOfStockAsync(Inventory inventory);

        // ==================== Stock Restored ====================

        Task NotifyStockRestoredAsync(Inventory inventory, int addedQuantity);

        // ==================== Reservation ====================

        Task NotifyReservationCreatedAsync(
            InventoryReservation reservation,
            string userId);

        Task NotifyReservationExpiredAsync(
            InventoryReservation reservation,
            string userId);

        Task NotifyReservationReleasedAsync(
            InventoryReservation reservation,
            string userId);

        // ==================== Sale ====================

        Task NotifySaleConfirmedAsync(
            InventorySale sale,
            string userId);

        // ==================== Movement ====================

        Task NotifyInventoryMovementAsync(
            InventoryMovement movement,
            string userId);
    }
}
