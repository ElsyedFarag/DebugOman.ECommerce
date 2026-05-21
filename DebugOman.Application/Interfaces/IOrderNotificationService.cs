using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
namespace DebugOman.Application.Interfaces
{
    public interface IOrderNotificationService
    {
        Task SendOrderStatusChangedNotificationAsync(Order order, OrderStatus oldStatus, OrderStatus newStatus);
    }
}
