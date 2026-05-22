using DebugOman.Application.Helpers.Constants;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using System.Text;

namespace DebugOman.Application.Services
{
    public class InventoryNotificationService(
        IEmailService emailService,
        INotificationService notificationService,
        ILogger<OrderNotificationService> logger,
        UserManager<ApplicationUser> userManager) : IInventoryNotificationService
    {

        // ==================== Low Stock ====================

        public async Task NotifyLowStockAsync(Inventory inventory)
        {
            await SendAdminInventoryNotificationAsync(
                inventory,
                title: $"⚠️ Low Stock Alert - {inventory.Product?.Name}",
                message: $"Product '{inventory.Product?.Name}' is running low. Available: {inventory.AvailableQuantity} (Min: {inventory.MinimumStockThreshold}).",
                type: NotificationType.Warning,
                emailSubject: $"Low Stock Alert: {inventory.Product?.Name}",
                buildHtml: () => BuildLowStockHtml(inventory)
            );
        }

        public async Task NotifyBulkLowStockAsync(IEnumerable<Inventory> inventories)
        {
            try
            {
                var list = inventories.ToList();
                var adminUserIds = await GetAdminUserIdsAsync();

                if (adminUserIds.Any())
                {
                    await notificationService.SendBulkNotificationAsync(
                        userIds: adminUserIds,
                        title: $"⚠️ {list.Count} Products Running Low on Stock",
                        message: "Multiple products have fallen below their minimum stock threshold. Please review inventory.",
                        type: NotificationType.Warning,
                        link: "/admin/inventory?filter=lowstock"
                    );

                    var admins = await userManager.GetUsersInRoleAsync(RoleConst.Admin);
                    foreach (var admin in admins.Where(a => !string.IsNullOrEmpty(a.Email)))
                    {
                        try
                        {
                            await emailService.SendAsync(
                                toEmail: admin.Email!,
                                toName: admin.UserName ?? "Admin",
                                subject: $"Bulk Low Stock Alert - {list.Count} Products",
                                htmlBody: BuildBulkLowStockHtml(list)
                            );
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, "Failed to send bulk low stock email to {Email}", admin.Email);
                        }
                    }

                    logger.LogInformation("Bulk low stock notifications sent for {Count} products", list.Count);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send bulk low stock notifications");
            }
        }

        // ==================== Out of Stock ====================

        public async Task NotifyOutOfStockAsync(Inventory inventory)
        {
            await SendAdminInventoryNotificationAsync(
                inventory,
                title: $"🚨 Out of Stock - {inventory.Product?.Name}",
                message: $"Product '{inventory.Product?.Name}' is now OUT OF STOCK.",
                type: NotificationType.Danger,
                emailSubject: $"Out of Stock Alert: {inventory.Product?.Name}",
                buildHtml: () => BuildOutOfStockHtml(inventory)
            );
        }

        // ==================== Stock Restored ====================

        public async Task NotifyStockRestoredAsync(Inventory inventory, int addedQuantity)
        {
            await SendAdminInventoryNotificationAsync(
                inventory,
                title: $"✅ Stock Restored - {inventory.Product?.Name}",
                message: $"Product '{inventory.Product?.Name}' has been restocked. Added: {addedQuantity}, Available: {inventory.AvailableQuantity}.",
                type: NotificationType.Success,
                emailSubject: $"Stock Restored: {inventory.Product?.Name}",
                buildHtml: () => BuildStockRestoredHtml(inventory, addedQuantity)
            );
        }

        // ==================== Reservation ====================

        public async Task NotifyReservationCreatedAsync(InventoryReservation reservation, string userId)
        {
            try
            {
                var title = $"Reservation Confirmed - Ref: {reservation.Reference}";
                var message = $"Reserved {reservation.Quantity} unit(s). " +
                              (reservation.ExpiryDate.HasValue
                                  ? $"Expires: {reservation.ExpiryDate.Value:dd MMM yyyy HH:mm}."
                                  : "No expiry.");

                await notificationService.SendNotificationAsync(
                    userId: userId,
                    title: title,
                    message: message,
                    type: NotificationType.Info,
                    link: $"/reservations/{reservation.Id}"
                );

                logger.LogInformation("Reservation created notification sent to user {UserId}, Ref: {Ref}", userId, reservation.Reference);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send reservation created notification for Ref {Ref}", reservation.Reference);
            }
        }

        public async Task NotifyReservationExpiredAsync(InventoryReservation reservation, string userId)
        {
            try
            {
                await notificationService.SendNotificationAsync(
                    userId: userId,
                    title: $"⏰ Reservation Expired - Ref: {reservation.Reference}",
                    message: $"Your reservation of {reservation.Quantity} unit(s) (Ref: {reservation.Reference}) has expired.",
                    type: NotificationType.Warning,
                    link: $"/reservations/{reservation.Id}"
                );

                logger.LogInformation("Reservation expired notification sent to user {UserId}, Ref: {Ref}", userId, reservation.Reference);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send reservation expired notification for Ref {Ref}", reservation.Reference);
            }
        }

        public async Task NotifyReservationReleasedAsync(InventoryReservation reservation, string userId)
        {
            try
            {
                await notificationService.SendNotificationAsync(
                    userId: userId,
                    title: $"Reservation Released - Ref: {reservation.Reference}",
                    message: $"Your reservation of {reservation.Quantity} unit(s) (Ref: {reservation.Reference}) has been released.",
                    type: NotificationType.Info,
                    link: $"/reservations/{reservation.Id}"
                );

                logger.LogInformation("Reservation released notification sent to user {UserId}, Ref: {Ref}", userId, reservation.Reference);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send reservation released notification for Ref {Ref}", reservation.Reference);
            }
        }

        // ==================== Sale ====================

        public async Task NotifySaleConfirmedAsync(InventorySale sale, string userId)
        {
            try
            {
                await notificationService.SendNotificationAsync(
                    userId: userId,
                    title: $"✅ Sale Confirmed - Order: {sale.OrderReference}",
                    message: $"Sale of {sale.Quantity} unit(s) confirmed for order '{sale.OrderReference}'.",
                    type: NotificationType.Success,
                    link: $"/orders/{sale.OrderReference}"
                );

                logger.LogInformation("Sale confirmed notification sent to user {UserId}, Order: {OrderRef}", userId, sale.OrderReference);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send sale confirmed notification for Order {OrderRef}", sale.OrderReference);
            }
        }

        // ==================== Movement ====================

        public async Task NotifyInventoryMovementAsync(InventoryMovement movement, string userId)
        {
            try
            {
                await notificationService.SendNotificationAsync(
                    userId: userId,
                    title: $"📦 Inventory Movement - {movement.MovementType}",
                    message: $"{movement.Quantity} unit(s) moved. Type: {movement.MovementType}. Ref: {movement.Reference}.",
                    type: NotificationType.Info,
                    link: $"/inventory/movements/{movement.Id}"
                );

                logger.LogInformation("Inventory movement notification sent to user {UserId}, MovementId: {MovementId}", userId, movement.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send inventory movement notification for MovementId {MovementId}", movement.Id);
            }
        }

        // ==================== Shared Admin Helper ====================

        private async Task SendAdminInventoryNotificationAsync(
            Inventory inventory,
            string title,
            string message,
            NotificationType type,
            string emailSubject,
            Func<string> buildHtml)
        {
            try
            {
                var adminUserIds = await GetAdminUserIdsAsync();

                if (adminUserIds.Any())
                {
                    await notificationService.SendBulkNotificationAsync(
                        userIds: adminUserIds,
                        title: title,
                        message: message,
                        type: type,
                        link: $"/admin/inventory/details?productId={inventory.ProductId}"
                    );

                    logger.LogInformation("Inventory notification sent to {Count} admins for ProductId {ProductId}",
                        adminUserIds.Count, inventory.ProductId);
                }

                var admins = await userManager.GetUsersInRoleAsync(RoleConst.Admin);
                foreach (var admin in admins.Where(a => !string.IsNullOrEmpty(a.Email)))
                {
                    try
                    {
                        await emailService.SendAsync(
                            toEmail: admin.Email!,
                            toName: admin.UserName ?? "Admin",
                            subject: emailSubject,
                            htmlBody: buildHtml()
                        );
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Failed to send inventory email to {Email}", admin.Email);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send admin inventory notification for ProductId {ProductId}", inventory.ProductId);
            }
        }

        private async Task<List<string>> GetAdminUserIdsAsync()
        {
            var admins = await userManager.GetUsersInRoleAsync(RoleConst.Admin);
            return admins.Select(a => a.Id).ToList();
        }

        // ==================== Email HTML Builders ====================

        private string BuildLowStockHtml(Inventory inventory)
        {
            var sb = new StringBuilder();
            AppendHtmlHeader(sb, "Low Stock Alert", "#ffc107");

            sb.Append("<div class=\"body\">");
            sb.AppendFormat("<p>Product <strong>{0}</strong> has fallen below its minimum stock threshold.</p>", inventory.Product?.Name);

            sb.Append("<div class=\"card\">");
            sb.Append("<table>");
            AppendTableRow(sb, "Product", inventory.Product?.Name ?? "N/A");
            AppendTableRow(sb, "Available Quantity", inventory.AvailableQuantity.ToString());
            AppendTableRow(sb, "Reserved Quantity", inventory.ReservedQuantity.ToString());
            AppendTableRow(sb, "Minimum Threshold", inventory.MinimumStockThreshold.ToString());
            AppendTableRow(sb, "Stock Status", inventory.StockStatus.ToString());
            sb.Append("</table>");
            sb.Append("</div>");

            sb.Append("<p style=\"background:#fff3cd;padding:12px;border-radius:6px;color:#856404\">");
            sb.Append("⚠️ Please restock this product to avoid interruptions.");
            sb.Append("</p>");
            sb.Append("</div>");

            AppendHtmlFooter(sb);
            return sb.ToString();
        }

        private string BuildOutOfStockHtml(Inventory inventory)
        {
            var sb = new StringBuilder();
            AppendHtmlHeader(sb, "Out of Stock Alert", "#dc3545");

            sb.Append("<div class=\"body\">");
            sb.AppendFormat("<p>Product <strong>{0}</strong> is now completely out of stock.</p>", inventory.Product?.Name);

            sb.Append("<div class=\"card\">");
            sb.Append("<table>");
            AppendTableRow(sb, "Product", inventory.Product?.Name ?? "N/A");
            AppendTableRow(sb, "Available Quantity", "0");
            AppendTableRow(sb, "Total Quantity", inventory.Quantity.ToString());
            AppendTableRow(sb, "Reserved Quantity", inventory.ReservedQuantity.ToString());
            AppendTableRow(sb, "Total Sold", inventory.SoldQuantity.ToString());
            sb.Append("</table>");
            sb.Append("</div>");

            sb.Append("<p style=\"background:#f8d7da;padding:12px;border-radius:6px;color:#721c24\">");
            sb.Append("🚨 Immediate restocking is required. New orders cannot be fulfilled.");
            sb.Append("</p>");
            sb.Append("</div>");

            AppendHtmlFooter(sb);
            return sb.ToString();
        }

        private string BuildStockRestoredHtml(Inventory inventory, int addedQuantity)
        {
            var sb = new StringBuilder();
            AppendHtmlHeader(sb, "Stock Restored", "#28a745");

            sb.Append("<div class=\"body\">");
            sb.AppendFormat("<p>Product <strong>{0}</strong> has been successfully restocked.</p>", inventory.Product?.Name);

            sb.Append("<div class=\"card\">");
            sb.Append("<table>");
            AppendTableRow(sb, "Product", inventory.Product?.Name ?? "N/A");
            AppendTableRow(sb, "Added Quantity", addedQuantity.ToString());
            AppendTableRow(sb, "Available Quantity", inventory.AvailableQuantity.ToString());
            AppendTableRow(sb, "Stock Status", inventory.StockStatus.ToString());
            sb.Append("</table>");
            sb.Append("</div>");

            sb.Append("<p style=\"background:#d4edda;padding:12px;border-radius:6px;color:#155724\">");
            sb.Append("✅ Stock has been restored. Orders can now be fulfilled.");
            sb.Append("</p>");
            sb.Append("</div>");

            AppendHtmlFooter(sb);
            return sb.ToString();
        }

        private string BuildBulkLowStockHtml(List<Inventory> inventories)
        {
            var sb = new StringBuilder();
            AppendHtmlHeader(sb, $"Bulk Low Stock Alert - {inventories.Count} Products", "#ffc107");

            sb.Append("<div class=\"body\">");
            sb.AppendFormat("<p><strong>{0} products</strong> have fallen below their minimum stock thresholds.</p>", inventories.Count);

            sb.Append("<div class=\"card\">");
            sb.Append("<table>");
            sb.Append("<tr style=\"background:#f8f9fa\">");
            sb.Append("<td><strong>Product</strong></td>");
            sb.Append("<td><strong>Available</strong></td>");
            sb.Append("<td><strong>Min Threshold</strong></td>");
            sb.Append("<td><strong>Status</strong></td>");
            sb.Append("</tr>");

            foreach (var inv in inventories)
            {
                sb.AppendFormat(
                    "<tr><td>{0}</td><td>{1}</td><td>{2}</td><td>{3}</td></tr>",
                    inv.Product?.Name ?? $"ProductId {inv.ProductId}",
                    inv.AvailableQuantity,
                    inv.MinimumStockThreshold,
                    inv.StockStatus
                );
            }

            sb.Append("</table>");
            sb.Append("</div>");

            sb.Append("<p style=\"background:#fff3cd;padding:12px;border-radius:6px;color:#856404\">");
            sb.Append("⚠️ Please review and restock the above products to avoid order fulfillment issues.");
            sb.Append("</p>");
            sb.Append("</div>");

            AppendHtmlFooter(sb);
            return sb.ToString();
        }

        // ==================== HTML Shared Helpers ====================

        private static void AppendHtmlHeader(StringBuilder sb, string title, string accentColor)
        {
            sb.Append("<!DOCTYPE html>");
            sb.Append("<html lang=\"en\">");
            sb.Append("<head>");
            sb.Append("<meta charset=\"utf-8\"/>");
            sb.Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"/>");
            sb.Append("<style>");
            sb.Append("body{font-family:Arial,sans-serif;background:#f4f4f4;margin:0;padding:0}");
            sb.Append(".wrapper{max-width:600px;margin:30px auto;background:#fff;border-radius:8px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,.08)}");
            sb.AppendFormat(".header{{background:{0};padding:28px 32px;text-align:center}}", accentColor);
            sb.Append(".header h1{color:#fff;margin:0;font-size:22px;letter-spacing:1px}");
            sb.Append(".body{padding:32px;color:#333;line-height:1.6}");
            sb.Append(".card{background:#f8f9fa;border-radius:6px;padding:18px 24px;margin:20px 0}");
            sb.Append(".card table{width:100%;border-collapse:collapse}");
            sb.Append(".card td{padding:8px 0;border-bottom:1px solid #dee2e6}");
            sb.Append(".card td:last-child{text-align:right;font-weight:bold}");
            sb.Append(".footer{background:#f8f9fa;padding:20px 32px;text-align:center;font-size:12px;color:#6c757d}");
            sb.Append("</style>");
            sb.Append("</head>");
            sb.Append("<body>");
            sb.Append("<div class=\"wrapper\">");
            sb.Append("<div class=\"header\">");
            sb.Append("<h1>DebugOman</h1>");
            sb.AppendFormat("<p style=\"color:#fff;margin:5px 0 0\">{0}</p>", title);
            sb.Append("</div>");
        }

        private static void AppendHtmlFooter(StringBuilder sb)
        {
            sb.Append("<div class=\"footer\">");
            sb.Append("<p>DebugOman &mdash; Inventory Management System</p>");
            sb.Append("<p style=\"margin-top:12px;font-size:11px\">This is an automated notification. Please do not reply directly to this message.</p>");
            sb.Append("</div>");
            sb.Append("</div>");
            sb.Append("</body>");
            sb.Append("</html>");
        }

        private static void AppendTableRow(StringBuilder sb, string label, string value)
        {
            sb.AppendFormat("<tr><td>{0}</td><td>{1}</td></tr>", label, value);
        }
    }
}