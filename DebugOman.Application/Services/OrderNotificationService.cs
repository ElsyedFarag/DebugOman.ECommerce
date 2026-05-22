using DebugOman.Application.Helpers.Constants;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Text;

namespace DebugOman.Application.Services
{
    public class OrderNotificationService(
        IEmailService emailService,
        INotificationService notificationService,
        ILogger<OrderNotificationService> logger,
        UserManager<ApplicationUser> userManager) : IOrderNotificationService
    {
        public async Task SendOrderStatusChangedNotificationAsync(
            Order order,
            OrderStatus oldStatus,
            OrderStatus newStatus)
        {
            if (!string.IsNullOrEmpty(order.CustomerEmail))
            {
                try
                {
                    var customerName = order.Customer?.FullName ?? order.CustomerName ?? "Customer";
                    var subject = GetEmailSubject(order.OrderNumber, newStatus);
                    var htmlBody = BuildStatusChangeHtml(customerName, order, oldStatus, newStatus);

                    await emailService.SendAsync(
                        toEmail: order.CustomerEmail,
                        toName: customerName,
                        subject: subject,
                        htmlBody: htmlBody);

                    logger.LogInformation("Email sent to customer {CustomerEmail} for order {OrderNumber}",
                        order.CustomerEmail, order.OrderNumber);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to send email to customer for order {OrderNumber}", order.OrderNumber);
                }
            }
            else
            {
                logger.LogWarning("Cannot send status notification for order {OrderId}: Customer email is missing", order.Id);
            }

            await SendCustomerSignalRNotificationAsync(order, oldStatus, newStatus);

            await SendAdminNotificationsAsync(order, oldStatus, newStatus);
        }

        private async Task SendCustomerSignalRNotificationAsync(Order order, OrderStatus oldStatus, OrderStatus newStatus)
        {
            try
            {
                if (!string.IsNullOrEmpty(order.Customer.IdentityUserId))
                {
                    var title = $"Order {order.OrderNumber} Status Update";
                    var message = $"Your order status has changed from {GetStatusArabicName(oldStatus)} to {GetStatusArabicName(newStatus)}";
                    var notificationType = GetNotificationTypeByStatus(newStatus);
                    var link = $"/orders/details/{order.Id}";

                    await notificationService.SendNotificationAsync(
                        userId: order.Customer.IdentityUserId,
                        title: title,
                        message: message,
                        type: notificationType,
                        link: link);

                    logger.LogInformation("SignalR notification sent to customer {UserId} for order {OrderNumber}",
                        order.Customer.IdentityUserId, order.OrderNumber);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send SignalR notification to customer for order {OrderNumber}", order.OrderNumber);
            }
        }

        private async Task SendAdminNotificationsAsync(Order order, OrderStatus oldStatus, OrderStatus newStatus)
        {
            try
            {
                var adminUserIds = await GetAdminUserIdsAsync();

                if (adminUserIds.Any())
                {
                    var title = GetAdminNotificationTitle(order.OrderNumber, newStatus);
                    var message = GetAdminNotificationMessage(order, oldStatus, newStatus);
                    var notificationType = GetNotificationTypeByStatus(newStatus);
                    var link = $"/admin/orders/details/{order.Id}";

                    await notificationService.SendBulkNotificationAsync(
                        userIds: adminUserIds,
                        title: title,
                        message: message,
                        type: notificationType,
                        link: link);

                    logger.LogInformation("Admin notifications sent for order {OrderNumber} status change from {OldStatus} to {NewStatus}",
                        order.OrderNumber, oldStatus, newStatus);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send admin notifications for order {OrderNumber}", order.OrderNumber);
            }
        }

        private async Task<List<string>> GetAdminUserIdsAsync()
        {
            // الحصول على المستخدمين في دور Admin
            var admins = await userManager.GetUsersInRoleAsync(RoleConst.Admin);
            return admins.Select(a => a.Id).ToList();
        }

        private string GetAdminNotificationTitle(string orderNumber, OrderStatus newStatus)
        {
            var statusArabicName = GetStatusArabicName(newStatus);
            return $"📦 Order {orderNumber} - Status Changed to {statusArabicName}";
        }

        private string GetAdminNotificationMessage(Order order, OrderStatus oldStatus, OrderStatus newStatus)
        {
            var customerName = order.Customer?.FullName ?? order.CustomerName ?? "Unknown Customer";

            var message = new StringBuilder();
            message.AppendLine($"**Order Details:**");
            message.AppendLine($"• Order Number: {order.OrderNumber}");
            message.AppendLine($"• Customer: {customerName}");
            message.AppendLine($"• Email: {order.CustomerEmail ?? "N/A"}");
            message.AppendLine($"• Status: {GetStatusArabicName(oldStatus)} → {GetStatusArabicName(newStatus)}");
            message.AppendLine($"• Total Amount: {order.TotalAmount:F3} OMR");
            message.AppendLine($"• Order Date: {order.CreatedAt:yyyy-MM-dd HH:mm}");

            if (order.OrderLines != null && order.OrderLines.Any())
            {
                message.AppendLine($"\n**Items ({order.OrderLines.Count}):**");
                foreach (var line in order.OrderLines.Take(5))
                {
                    message.AppendLine($"  • {line.Quantity} x {line.ProductNameSnapshot} = {(line.UnitPrice * line.Quantity):F3} OMR");
                }
                if (order.OrderLines.Count > 5)
                {
                    message.AppendLine($"  • ... and {order.OrderLines.Count - 5} more items");
                }
            }

            if (newStatus == OrderStatus.Shipped)
            {
                message.AppendLine($"\n**Tracking Info:**");
                // يمكن إضافة معلومات التتبع إذا كانت موجودة
                // message.AppendLine($"• Tracking Number: {order.TrackingNumber}");
            }

            if (newStatus == OrderStatus.Cancelled)
            {
                message.AppendLine($"\n⚠️ **Action Required:** This order was cancelled. Please check if any refund is needed.");
            }
            else if (newStatus == OrderStatus.Delivered)
            {
                message.AppendLine($"\n✅ **Action Required:** Confirm delivery and update inventory if needed.");
            }

            return message.ToString();
        }

        private NotificationType GetNotificationTypeByStatus(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Cancelled => NotificationType.Danger,
                OrderStatus.Delivered => NotificationType.Success,
                OrderStatus.Shipped => NotificationType.Info,
                OrderStatus.Confirmed => NotificationType.Success,
                OrderStatus.ReadyToShip => NotificationType.Warning,
                OrderStatus.Pending => NotificationType.Warning,
                _ => NotificationType.Info
            };
        }

        private string GetEmailSubject(string orderNumber, OrderStatus newStatus)
        {
            var statusText = GetStatusArabicName(newStatus);
            return $"Order {orderNumber} Status Updated to {statusText} | DebugOman";
        }

        private string GetStatusArabicName(OrderStatus status)
        {
            return status switch
            {
                OrderStatus.Pending => "Pending",
                OrderStatus.Confirmed => "Confirmed",
                OrderStatus.ReadyToShip => "Ready to Ship",
                OrderStatus.Shipped => "Shipped",
                OrderStatus.Delivered => "Delivered",
                OrderStatus.Completed => "Completed",
                OrderStatus.Cancelled => "Cancelled",
                _ => status.ToString()
            };
        }

        private string BuildStatusChangeHtml(
            string customerName,
            Order order,
            OrderStatus oldStatus,
            OrderStatus newStatus)
        {
            var sb = new StringBuilder();

            sb.Append("<!DOCTYPE html>");
            sb.Append("<html lang=\"en\">");
            sb.Append("<head>");
            sb.Append("<meta charset=\"utf-8\"/>");
            sb.Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"/>");
            sb.Append("<style>");
            sb.Append("body{font-family:Arial,sans-serif;background:#f4f4f4;margin:0;padding:0}");
            sb.Append(".wrapper{max-width:600px;margin:30px auto;background:#fff;border-radius:8px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08)}");
            sb.Append(".header{background:#212529;padding:28px 32px;text-align:center}");
            sb.Append(".header h1{color:#fff;margin:0;font-size:22px;letter-spacing:1px}");
            sb.Append(".status-badge{display:inline-block;padding:6px 12px;border-radius:20px;font-size:14px;font-weight:bold}");
            sb.Append(".status-old{background:#6c757d;color:#fff}");
            sb.Append(".status-new{background:#28a745;color:#fff}");
            sb.Append(".arrow{font-size:20px;margin:0 10px;color:#6c757d}");
            sb.Append(".body{padding:32px;color:#333;line-height:1.6}");
            sb.Append(".card{background:#f8f9fa;border-radius:6px;padding:18px 24px;margin:20px 0}");
            sb.Append(".card table{width:100%;border-collapse:collapse}");
            sb.Append(".card td{padding:8px 0;border-bottom:1px solid #dee2e6}");
            sb.Append(".card td:last-child{text-align:right;font-weight:bold}");
            sb.Append(".total{font-size:18px;color:#212529}");
            sb.Append(".footer{background:#f8f9fa;padding:20px 32px;text-align:center;font-size:12px;color:#6c757d}");
            sb.Append("</style>");
            sb.Append("</head>");
            sb.Append("<body>");
            sb.Append("<div class=\"wrapper\">");

            // Header
            sb.Append("<div class=\"header\">");
            sb.Append("<h1>DebugOman</h1>");
            sb.Append("<p>Order Status Update</p>");
            sb.Append("</div>");

            // Body
            sb.Append("<div class=\"body\">");
            sb.AppendFormat("<p>Dear <strong>{0}</strong>,</p>", customerName);
            sb.AppendFormat("<p>The status of your order <strong>#{0}</strong> has been updated.</p>", order.OrderNumber);

            // Status change display
            sb.Append("<div style=\"text-align:center;margin:25px 0\">");
            sb.AppendFormat("<span class=\"status-badge status-old\">{0}</span>", GetStatusArabicName(oldStatus));
            sb.Append("<span class=\"arrow\">→</span>");
            sb.AppendFormat("<span class=\"status-badge status-new\">{0}</span>", GetStatusArabicName(newStatus));
            sb.Append("</div>");

            // Order summary card
            sb.Append("<div class=\"card\">");
            sb.Append("<h3 style=\"margin-top:0;margin-bottom:15px\">Order Summary</h3>");
            sb.Append("<table>");

            // Order items
            if (order.OrderLines != null && order.OrderLines.Any())
            {
                sb.Append("<tr><td colspan=\"2\" style=\"padding-bottom:10px\"><strong>Items:</strong></td></tr>");
                foreach (var line in order.OrderLines.Take(3))
                {
                    sb.AppendFormat(
                        "<tr><td style=\"padding-left:15px\">{0} x {1}</td><td>{2} OMR</td></tr>",
                        line.Quantity,
                        line.ProductNameSnapshot?.Length > 30 ? line.ProductNameSnapshot.Substring(0, 30) + "..." : line.ProductNameSnapshot ?? "Product",
                        (line.UnitPrice * line.Quantity).ToString("F3"));
                }
                if (order.OrderLines.Count > 3)
                {
                    sb.AppendFormat(
                        "<tr><td colspan=\"2\" style=\"color:#6c757d\">... and {0} more item(s)</td></tr>",
                        order.OrderLines.Count - 3);
                }
            }

            sb.AppendFormat(
                "<tr><td style=\"padding-top:12px\"><strong>Total Amount</strong></td>" +
                "<td style=\"padding-top:12px\" class=\"total\"><strong>{0} OMR</strong></td></tr>",
                order.TotalAmount.ToString("F3"));

            // Shipping info if available
            if (!string.IsNullOrEmpty(order.ShippingAddress))
            {
                sb.Append("<tr><td colspan=\"2\" style=\"padding-top:12px\"><strong>Shipping Address:</strong></td></tr>");
                sb.AppendFormat("<tr><td colspan=\"2\" style=\"padding-left:15px\">{0}</td></tr>", order.ShippingAddress);
                if (!string.IsNullOrEmpty(order.ShippingCity))
                    sb.AppendFormat("<tr><td colspan=\"2\" style=\"padding-left:15px\">{0}</td></tr>", order.ShippingCity);
            }

            sb.Append("</table>");
            sb.Append("</div>");

            // Additional info based on status
            if (newStatus == OrderStatus.Shipped && order.ShippedDate.HasValue)
            {
                sb.Append("<p style=\"background:#e8f4fd;padding:12px;border-radius:6px\">");
                sb.AppendFormat("📦 Your order has been shipped on {0:dd MMMM yyyy}. ", order.ShippedDate.Value);
                sb.Append("You will receive tracking information shortly.");
                sb.Append("</p>");
            }
            else if (newStatus == OrderStatus.Delivered && order.DeliveredDate.HasValue)
            {
                sb.Append("<p style=\"background:#d4edda;padding:12px;border-radius:6px;color:#155724\">");
                sb.AppendFormat("✅ Your order has been delivered on {0:dd MMMM yyyy}. ", order.DeliveredDate.Value);
                sb.Append("Thank you for shopping with DebugOman!");
                sb.Append("</p>");
            }
            else if (newStatus == OrderStatus.Cancelled)
            {
                sb.Append("<p style=\"background:#f8d7da;padding:12px;border-radius:6px;color:#721c24\">");
                sb.Append("⚠️ Your order has been cancelled. If you have any questions, please contact our support team.");
                sb.Append("</p>");
            }
            else if (newStatus == OrderStatus.Confirmed)
            {
                sb.Append("<p style=\"background:#e8f4fd;padding:12px;border-radius:6px\">");
                sb.Append("✓ Your order has been confirmed and is being processed.");
                sb.Append("</p>");
            }

            sb.Append("<p style=\"margin-top:20px\">");
            sb.Append("You can track your order status by logging into your account or contacting our support team.");
            sb.Append("</p>");

            sb.Append("<hr style=\"margin:25px 0;border:none;border-top:1px solid #dee2e6\"/>");
            sb.Append("<p style=\"font-size:13px;color:#6c757d\">");
            sb.Append("Need help? Contact us at <a href=\"mailto:support@debugoman.com\">support@debugoman.com</a> or call +968 XXXXXXXX");
            sb.Append("</p>");

            sb.Append("</div>");

            // Footer
            sb.Append("<div class=\"footer\">");
            sb.Append("<p>DebugOman &mdash; Your Trusted Technology Partner</p>");
            sb.Append("<p style=\"margin-top:12px;font-size:11px\">");
            sb.Append("This is an automated notification. Please do not reply directly to this message.");
            sb.Append("</p>");
            sb.Append("</div>");

            sb.Append("</div>");
            sb.Append("</body>");
            sb.Append("</html>");

            return sb.ToString();
        }
    }
}