using DebugOman.Application.DTOs.Quotations;
using DebugOman.Application.Helpers.Constants;
using DebugOman.Application.Interfaces;
using DebugOman.Application.Pdf;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DebugOman.Application.Services
{
    public class QuotationService(IUnitOfWork unitOfWork,
        IEmailService emailService,
        ILogger<QuotationService> logger,
        UserManager<ApplicationUser> userManager) 
        : IQuotationService
    {

        // ═══════════════════════════════════════════════════
        //  Create
        // ═══════════════════════════════════════════════════
        public async Task<Quotation> CreateQuotationAsync(CreateQuotationDto dto, int employeeId)
        {
            var customerId = await ResolveCustomerAsync(dto);

            var quotation = new Quotation
            {
                CustomerId = customerId,
                QuotationDate = DateTime.UtcNow,
                ValidUntil = dto.ValidUntil ?? DateTime.UtcNow.AddDays(30),
                Status = QuotationStatus.Draft,
                Notes = dto.Notes,
                TermsAndConditions = dto.TermsAndConditions,
                SpecialDiscountPercentage = dto.SpecialDiscountPercentage ?? 0,
                SpecialDiscountReason = dto.SpecialDiscountReason,
                FollowUpDate = dto.FollowUpDate,
                CreatedByEmployeeId = employeeId,
                CreatedAt = DateTime.UtcNow,
                QuotationItems = []
            };

            quotation.GenerateQuotationNumber();

            await ApplyTemplateAsync(quotation, dto.TemplateId);

            foreach (var itemDto in dto.Items)
                await AddQuotationItemAsync(quotation, itemDto);

            CalculateTotals(quotation);

            await unitOfWork.Repository<Quotation>().AddAsync(quotation);
            await unitOfWork.SaveChangesAsync();

            return await GetQuotationWithDetailsAsync(quotation.Id)
                ?? throw new InvalidOperationException("Failed to retrieve created quotation.");
        }

        // ═══════════════════════════════════════════════════
        //  Send + Email
        // ═══════════════════════════════════════════════════
        public async Task<Quotation> SendQuotationAsync(int id, int employeeId)
        {
            var quotation = await GetQuotationWithDetailsAsync(id)
                ?? throw new ArgumentException($"Quotation {id} not found.");

            if (quotation.Status is not (QuotationStatus.Draft or QuotationStatus.Negotiating))
                throw new InvalidOperationException(
                    $"Cannot send quotation with status {quotation.Status}.");

            // ── 1. تحديث الحالة ────────────────────────────
            var updated = await UpdateQuotationStatusAsync(id, new UpdateQuotationStatusDto
            {
                Status = QuotationStatus.Sent,
                Notes = "Quotation sent to customer"
            }, employeeId);

            // ── 2. إرسال الإيميل ────────────────────────────
            var email = quotation.Customer?.Email;

            if (!string.IsNullOrWhiteSpace(email))
            {
                try
                {
                    // ✅ FIX: pdfBytes ممرَّر فعلاً (كان null من قبل)
                    var pdfBytes = QuotationPdfDocument.Generate(quotation);
                    var customerName = quotation.Customer?.FullName ?? "Valued Customer";

                    await emailService.SendQuotationEmailAsync(
                        toEmail: email,
                        toName: customerName,
                        quotationNumber: quotation.QuotationNumber,
                        validUntil: quotation.ValidUntil,
                        totalAmount: quotation.GetDiscountedTotal(),
                        pdfAttachment: pdfBytes);

                    logger.LogInformation(
                        "Quotation {Number} emailed successfully to {Email}",
                        quotation.QuotationNumber, email);
                }
                catch (Exception ex)
                {
                    // فشل الإيميل لا يُلغي تحديث الحالة
                    logger.LogWarning(ex,
                        "Status updated but email failed for quotation {Id}", id);
                }
            }
            else
            {
                logger.LogInformation(
                    "Quotation {Id} sent — no customer email on file, skipping email", id);
            }

            return updated;
        }

        // ═══════════════════════════════════════════════════
        //  Update Status
        // ═══════════════════════════════════════════════════
        public async Task<Quotation> UpdateQuotationStatusAsync(
            int id, UpdateQuotationStatusDto dto, int employeeId)
        {
            var quotation = await GetQuotationWithDetailsAsync(id)
                ?? throw new ArgumentException($"Quotation with ID {id} not found.");

            // ✅ FIX: تبسيط null check
            quotation.History ??= [];

            var oldStatus = quotation.Status;
            if (oldStatus == dto.Status)
                return quotation;

            quotation.Status = dto.Status;
            quotation.UpdatedAt = DateTime.UtcNow;

            switch (dto.Status)
            {
                case QuotationStatus.Sent:
                    quotation.SentAt ??= DateTime.UtcNow;
                    break;

                case QuotationStatus.Rejected:
                    quotation.RejectionReason = dto.RejectionReason ?? quotation.RejectionReason;
                    quotation.RejectedAt = DateTime.UtcNow;
                    quotation.RejectedByEmployeeId = employeeId;
                    break;

                case QuotationStatus.Accepted:
                    quotation.FollowUpDate ??= DateTime.UtcNow.AddDays(3);
                    break;

                case QuotationStatus.Expired:
                case QuotationStatus.Cancelled:
                case QuotationStatus.Converted:
                    quotation.FollowUpDate = null;
                    break;
            }

            quotation.History.Add(new QuotationHistory
            {
                OldStatus = oldStatus,
                NewStatus = dto.Status,
                ChangeReason = dto.ChangeReason,
                Notes = dto.Notes,
                ChangedByEmployeeId = employeeId,
                ChangedAt = DateTime.UtcNow,
                IsSystemAction = false
            });

            unitOfWork.Repository<Quotation>().Update(quotation);
            await unitOfWork.SaveChangesAsync();

            return await GetQuotationWithDetailsAsync(id)
                ?? throw new InvalidOperationException("Failed to retrieve updated quotation.");
        }

        // ═══════════════════════════════════════════════════
        //  Queries
        // ═══════════════════════════════════════════════════
        public async Task<Quotation?> GetQuotationByIdAsync(int id)
            => await GetQuotationWithDetailsAsync(id);

        public async Task<Quotation?> GetQuotationByNumberAsync(string quotationNumber)
            => await unitOfWork.Repository<Quotation>().Query()
                .Include(q => q.Customer)
                .Include(q => q.CreatedByEmployee)
                .Include(q => q.QuotationItems)
                .Include(q => q.History).ThenInclude(h => h.ChangedByEmployee)
                .FirstOrDefaultAsync(q => q.QuotationNumber == quotationNumber);

        public async Task<IEnumerable<Quotation>> GetQuotationsByCustomerAsync(int customerId)
            => await unitOfWork.Repository<Quotation>().Query()
                .Include(q => q.QuotationItems)
                .Where(q => q.CustomerId == customerId && !q.IsArchived)
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();

        public async Task<IEnumerable<Quotation>> GetQuotationsByStatusAsync(QuotationStatus status)
            => await unitOfWork.Repository<Quotation>().Query()
                .Include(q => q.Customer)
                .Include(q => q.QuotationItems)
                .Where(q => q.Status == status && !q.IsArchived)
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();

        public async Task<(IEnumerable<Quotation> Items, int TotalCount)> GetQuotationsPagedAsync(
            int page, int pageSize,
            QuotationStatus? status = null,
            string? searchTerm = null)
        {
            var query = unitOfWork.Repository<Quotation>().Query()
                .Include(q => q.Customer)
                .Include(q => q.QuotationItems)
                .Where(q => !q.IsArchived);

            if (status.HasValue)
                query = query.Where(q => q.Status == status.Value);

            if (!string.IsNullOrWhiteSpace(searchTerm))
                query = query.Where(q =>
                    q.QuotationNumber.Contains(searchTerm) ||
                    (q.Customer != null &&
                     (q.Customer.FirstName + " " + q.Customer.LastName).Contains(searchTerm)));

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(q => q.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<IEnumerable<Quotation>> GetExpiringQuotationsAsync(int daysThreshold = 7)
        {
            var expiryDate = DateTime.UtcNow.AddDays(daysThreshold);
            return await unitOfWork.Repository<Quotation>().Query()
                .Include(q => q.Customer)
                .Where(q => !q.IsArchived &&
                            q.Status == QuotationStatus.Sent &&
                            q.ValidUntil <= expiryDate &&
                            q.ValidUntil >= DateTime.UtcNow)
                .OrderBy(q => q.ValidUntil)
                .ToListAsync();
        }

        public async Task<QuotationStatisticsDto> GetQuotationStatisticsAsync(
            DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = unitOfWork.Repository<Quotation>().Query().Where(q => !q.IsArchived);

            if (fromDate.HasValue) query = query.Where(q => q.CreatedAt >= fromDate.Value);
            if (toDate.HasValue) query = query.Where(q => q.CreatedAt <= toDate.Value);

            var quotations = await query.ToListAsync();
            var total = quotations.Count;

            var stats = new QuotationStatisticsDto
            {
                TotalQuotations = total,
                DraftCount = quotations.Count(q => q.Status == QuotationStatus.Draft),
                SentCount = quotations.Count(q => q.Status == QuotationStatus.Sent),
                AcceptedCount = quotations.Count(q => q.Status == QuotationStatus.Accepted),
                RejectedCount = quotations.Count(q => q.Status == QuotationStatus.Rejected),
                ExpiredCount = quotations.Count(q => q.Status == QuotationStatus.Expired),
                ConvertedCount = quotations.Count(q => q.Status == QuotationStatus.Converted),
                TotalAmount = quotations.Sum(q => q.TotalAmount),
                AcceptedAmount = quotations.Where(q => q.Status == QuotationStatus.Accepted).Sum(q => q.TotalAmount),
                ConvertedAmount = quotations.Where(q => q.Status == QuotationStatus.Converted).Sum(q => q.TotalAmount),
                // ✅ FIX: Count > 0 بدل Any()
                ConversionRate = total > 0
                    ? (double)quotations.Count(q => q.Status == QuotationStatus.Converted) / total * 100
                    : 0
            };

            var responded = quotations
                .Where(q => q.SentAt.HasValue &&
                            q.Status is QuotationStatus.Accepted
                                     or QuotationStatus.Converted
                                     or QuotationStatus.Rejected)
                .ToList();

            // ✅ FIX: Count > 0 بدل Any()
            if (responded.Count > 0)
            {
                var totalDays = responded.Sum(q =>
                {
                    var responseDate = q.Status is QuotationStatus.Accepted or QuotationStatus.Converted
                        ? q.ConvertedToOrderAt ?? q.UpdatedAt ?? DateTime.UtcNow
                        : q.RejectedAt ?? q.UpdatedAt ?? DateTime.UtcNow;
                    return (responseDate - q.SentAt!.Value).TotalDays;
                });
                stats.AverageResponseTime = totalDays / responded.Count;
            }

            return stats;
        }

        // ═══════════════════════════════════════════════════
        //  Follow-up
        // ═══════════════════════════════════════════════════
        public async Task<Quotation> AddFollowUpAsync(int id, string notes, int employeeId)
        {
            var quotation = await GetQuotationWithDetailsAsync(id)
                ?? throw new ArgumentException($"Quotation {id} not found.");

            // ✅ FIX: compound assignment
            quotation.FollowUpCount = (quotation.FollowUpCount ?? 0) + 1;
            quotation.LastFollowUpNotes = notes;
            quotation.UpdatedAt = DateTime.UtcNow;
            quotation.FollowUpDate = DateTime.UtcNow.AddDays(3);

            quotation.History.Add(new QuotationHistory
            {
                OldStatus = quotation.Status,
                NewStatus = quotation.Status,
                ChangeReason = "Follow-up performed",
                Notes = notes,
                ChangedByEmployeeId = employeeId,
                ChangedAt = DateTime.UtcNow
            });

            unitOfWork.Repository<Quotation>().Update(quotation);
            await unitOfWork.SaveChangesAsync();

            return await GetQuotationWithDetailsAsync(id)!;
        }

        // ═══════════════════════════════════════════════════
        //  Convert to Order
        // ═══════════════════════════════════════════════════
        public async Task<Order> ConvertToOrderAsync(int quotationId, int employeeId)
        {
            var quotation = await GetQuotationWithDetailsAsync(quotationId)
                ?? throw new ArgumentException($"Quotation {quotationId} not found.");

            if (!quotation.CanBeConvertedToOrder())
                throw new InvalidOperationException(
                    $"Quotation {quotation.QuotationNumber} cannot be converted to order.");

            var order = new Order
            {
                // ✅ FIX: Substring → [..4]
                OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
                Source = OrderSource.Quotation,
                CustomerId = quotation.CustomerId,
                CustomerName = $"{quotation.Customer?.FirstName} {quotation.Customer?.LastName}".Trim(),
                CustomerEmail = quotation.Customer?.Email,
                CustomerPhone = quotation.Customer?.PhoneNumber,
                OrderDate = DateTime.UtcNow,
                Status = OrderStatus.Pending,
                SubTotal = quotation.SubTotal,
                Discount = quotation.Discount,
                Tax = quotation.Tax,
                ShippingCost = quotation.ShippingCost,
                TotalAmount = quotation.TotalAmount,
                PaymentStatus = PaymentStatus.Pending,
                Notes = $"Converted from Quotation: {quotation.QuotationNumber}",
                CreatedAt = DateTime.UtcNow,
                OrderLines = []
            };

            foreach (var qi in quotation.QuotationItems)
            {
                order.OrderLines.Add(new OrderLine
                {
                    ProductId = qi.IsManualProduct ? null : qi.ProductId,
                    ProductNameSnapshot = qi.IsManualProduct
                        ? qi.ManualProductName ?? "Manual Product"
                        : qi.ProductNameSnapshot ?? string.Empty,
                    Quantity = qi.Quantity,
                    UnitPrice = qi.UnitPrice,
                    TotalPrice = qi.TotalPrice,
                    CreatedAt = DateTime.UtcNow
                });
            }

            quotation.Status = QuotationStatus.Converted;
            quotation.ConvertedToOrderAt = DateTime.UtcNow;
            quotation.UpdatedAt = DateTime.UtcNow;
            quotation.History.Add(new QuotationHistory
            {
                OldStatus = QuotationStatus.Accepted,
                NewStatus = QuotationStatus.Converted,
                ChangeReason = "Converted to Order",
                Notes = $"Order created: {order.OrderNumber}",
                ChangedByEmployeeId = employeeId,
                ChangedAt = DateTime.UtcNow
            });

            await unitOfWork.Repository<Order>().AddAsync(order);
            await unitOfWork.SaveChangesAsync();

            quotation.OrderId = order.Id;
            unitOfWork.Repository<Quotation>().Update(quotation);
            await unitOfWork.SaveChangesAsync();

            return order;
        }

        // ═══════════════════════════════════════════════════
        //  Convert to Invoice
        // ═══════════════════════════════════════════════════
        public async Task<Invoice> ConvertToInvoiceAsync(int quotationId, int employeeId)
        {
            var quotation = await GetQuotationWithDetailsAsync(quotationId)
                ?? throw new ArgumentException($"Quotation {quotationId} not found.");

            if (!quotation.CanBeConvertedToInvoice())
                throw new InvalidOperationException(
                    $"Quotation {quotation.QuotationNumber} cannot be converted to invoice.");

            // ✅ FIX: إزالة unnecessary assignment
            Order order;
            if (!quotation.OrderId.HasValue)
                order = await ConvertToOrderAsync(quotationId, employeeId);
            else
                order = await unitOfWork.Repository<Order>().GetByIdAsync(quotation.OrderId.Value)
                    ?? throw new InvalidOperationException("Associated order not found.");

            var invoice = new Invoice
            {
                // ✅ FIX: Substring → [..4]
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..4].ToUpper()}",
                OrderId = order.Id,
                CustomerId = quotation.CustomerId,
                InvoiceDate = DateTime.UtcNow,
                Status = InvoiceStatus.Draft,
                PaymentStatus = PaymentStatus.Pending,
                SubTotal = quotation.SubTotal,
                Discount = quotation.Discount,
                Tax = quotation.Tax,
                ShippingCost = quotation.ShippingCost,
                TotalAmount = quotation.TotalAmount,
                PaidAmount = 0,
                DueDate = DateTime.UtcNow.AddDays(15),
                Notes = $"Created from Quotation: {quotation.QuotationNumber}",
                CreatedAt = DateTime.UtcNow,
                InvoiceItems = []
            };

            foreach (var qi in quotation.QuotationItems)
            {
                invoice.InvoiceItems.Add(new InvoiceItem
                {
                    ProductId = qi.IsManualProduct ? 0 : qi.ProductId!.Value,
                    ProductNameSnapshot = qi.IsManualProduct
                        ? qi.ManualProductName ?? "Manual Product"
                        : qi.ProductNameSnapshot ?? string.Empty,
                    Quantity = qi.Quantity,
                    UnitPrice = qi.UnitPrice,
                    TotalPrice = qi.TotalPrice
                });
            }

            quotation.Status = QuotationStatus.Converted;
            quotation.ConvertedToInvoiceAt = DateTime.UtcNow;
            quotation.UpdatedAt = DateTime.UtcNow;
            quotation.History.Add(new QuotationHistory
            {
                OldStatus = QuotationStatus.Accepted,
                NewStatus = QuotationStatus.Converted,
                ChangeReason = "Converted to Invoice",
                Notes = $"Invoice created: {invoice.InvoiceNumber}",
                ChangedByEmployeeId = employeeId,
                ChangedAt = DateTime.UtcNow
            });

            await unitOfWork.Repository<Invoice>().AddAsync(invoice);
            await unitOfWork.SaveChangesAsync();

            quotation.InvoiceId = invoice.Id;
            unitOfWork.Repository<Quotation>().Update(quotation);
            await unitOfWork.SaveChangesAsync();

            return invoice;
        }

        // ═══════════════════════════════════════════════════
        //  Delete / Archive
        // ═══════════════════════════════════════════════════
        public async Task<bool> DeleteQuotationAsync(int id)
        {
            var quotation = await unitOfWork.Repository<Quotation>().GetByIdAsync(id);
            if (quotation is null) return false;

            if (quotation.Status is not (QuotationStatus.Draft or QuotationStatus.Rejected))
                throw new InvalidOperationException(
                    $"Cannot delete quotation with status {quotation.Status}.");

            unitOfWork.Repository<Quotation>().Delete(quotation);
            await unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ArchiveQuotationAsync(int id)
        {
            var quotation = await unitOfWork.Repository<Quotation>().GetByIdAsync(id);
            if (quotation is null) return false;

            quotation.IsArchived = true;
            quotation.UpdatedAt = DateTime.UtcNow;

            unitOfWork.Repository<Quotation>().Update(quotation);
            await unitOfWork.SaveChangesAsync();
            return true;
        }

        // ═══════════════════════════════════════════════════
        //  Private Helpers
        // ═══════════════════════════════════════════════════
        private async Task<int?> ResolveCustomerAsync(CreateQuotationDto dto)
        {
            if (!dto.IsNewCustomer || string.IsNullOrWhiteSpace(dto.NewCustomerName))
                return dto.CustomerId;

            var parts = dto.NewCustomerName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var firstName = parts.FirstOrDefault() ?? "";
            var lastName = parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : "";

            var customerRepo = unitOfWork.Repository<Customer>();
            var customer = await customerRepo.FirstOrDefaultAsync(x => x.Email == dto.NewCustomerEmail);

            if (customer is not null)
            {
                customer.FirstName = firstName;
                customer.LastName = lastName;
                customer.Address = dto.NewCustomerAddress;
                customer.PhoneNumber = dto.NewCustomerPhone;
                customerRepo.Update(customer);
                await unitOfWork.SaveChangesAsync();
                return customer.Id;
            }

            var user = new ApplicationUser
            {
                UserName = dto.NewCustomerEmail,
                Email = dto.NewCustomerEmail,
                Name = dto.NewCustomerName,
                PhoneNumber = dto.NewCustomerPhone,
            };
            var result = await userManager.CreateAsync(user);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to create user for new customer: {errors}");

            }

            await userManager.AddToRoleAsync(user, RoleConst.Customer);

           

            var newCustomer = new Customer
            {
                IdentityUserId = user.Id,
                FirstName = firstName,
                LastName = lastName,
                Email = dto.NewCustomerEmail,
                PhoneNumber = dto.NewCustomerPhone,
                Address = dto.NewCustomerAddress,
                CreatedAt = DateTime.UtcNow
            };

            await customerRepo.AddAsync(newCustomer);
            await unitOfWork.SaveChangesAsync();
            return newCustomer.Id;
        }

        private async Task ApplyTemplateAsync(Quotation quotation, int? templateId)
        {
            if (!templateId.HasValue) return;

            var template = await unitOfWork.Repository<QuotationTemplate>().Query()
                .Include(t => t.TemplateItems)
                .FirstOrDefaultAsync(t => t.Id == templateId && t.IsActive);

            if (template is null) return;

            // ✅ FIX: AddRange على الـ collection مباشرة
            foreach (var t in template.TemplateItems.OrderBy(x => x.SortOrder))
            {
                quotation.QuotationItems.Add(new QuotationItem
                {
                    IsManualProduct = t.IsManualProduct,
                    ProductId = t.ProductId,
                    ManualProductName = t.ManualProductName,
                    ManualProductSku = t.ManualProductSku,
                    ManualProductDescription = t.ManualProductDescription,
                    Quantity = t.DefaultQuantity,
                    UnitPrice = t.UnitPrice,
                    LineDiscountPercentage = t.LineDiscountPercentage,
                    Notes = t.Notes,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        private async Task AddQuotationItemAsync(Quotation quotation, CreateQuotationItemDto dto)
        {
            var item = new QuotationItem
            {
                Quantity = dto.Quantity,
                UnitPrice = dto.UnitPrice,
                SpecialPrice = dto.SpecialPrice,
                LineDiscountPercentage = dto.LineDiscountPercentage,
                Notes = dto.Notes,
                ExpectedDeliveryDays = dto.ExpectedDeliveryDays,
                EstimatedCostPerUnit = dto.EstimatedCostPerUnit,
                ProductImageUrl = dto.ProductImageUrl,
                CreatedAt = DateTime.UtcNow
            };

            if (dto.IsManualProduct)
            {
                item.IsManualProduct = true;
                item.ManualProductName = dto.ManualProductName;
                item.ManualProductSku = dto.ManualProductSku;
                item.ManualProductDescription = dto.ManualProductDescription;
                item.ProductId = null;

                ApplyPriceAndDiscount(item, dto.SpecialPrice ?? dto.UnitPrice, dto.Quantity, dto.LineDiscountPercentage);
            }
            else if (dto.ProductId.HasValue)
            {
                var product = await unitOfWork.Repository<Product>().GetByIdAsync(dto.ProductId.Value)
                    ?? throw new ArgumentException($"Product with ID {dto.ProductId} not found.");

                item.ProductId = product.Id;
                item.IsManualProduct = false;
                item.ProductNameSnapshot = product.Name;
                item.ProductSkuSnapshot = product.Sku;
                item.ProductDescriptionSnapshot = product.ShortDescription;

                if (!dto.SpecialPrice.HasValue && dto.UnitPrice == 0)
                    item.UnitPrice = product.HasActiveDiscount()
                        ? product.GetDiscountedPrice()
                        : product.Price;

                ApplyPriceAndDiscount(item, dto.SpecialPrice ?? item.UnitPrice, dto.Quantity, dto.LineDiscountPercentage);
            }
            else
            {
                throw new ArgumentException("Either ProductId or IsManualProduct must be specified.");
            }

            quotation.QuotationItems.Add(item);
        }

        // ✅ extracted helper — DRY لحساب السعر والخصم
        private static void ApplyPriceAndDiscount(
            QuotationItem item, decimal unitPrice, int quantity, decimal discountPct)
        {
            item.TotalPrice = unitPrice * quantity;

            if (discountPct > 0)
            {
                item.LineDiscountAmount = item.TotalPrice * (discountPct / 100);
                item.TotalPrice -= item.LineDiscountAmount;
            }
        }

        // ✅ FIX: static — لا تصل لـ instance data
        private static void CalculateTotals(Quotation q)
        {
            q.SubTotal = q.QuotationItems.Sum(i => i.TotalPrice);
            q.Discount = q.QuotationItems.Sum(i => i.LineDiscountAmount);

            var taxable = q.SubTotal - q.Discount;
            q.Tax = taxable * 0.05m;
            q.ShippingCost = q.SubTotal > 500 ? 0 : 25;
            q.TotalAmount = q.SubTotal - q.Discount + q.Tax + q.ShippingCost;

            if (q.SpecialDiscountPercentage > 0)
                q.TotalAmount -= q.TotalAmount * (q.SpecialDiscountPercentage / 100);
        }

        private async Task<Quotation?> GetQuotationWithDetailsAsync(int id)
            => await unitOfWork.Repository<Quotation>().Query()
                .Include(q => q.Customer)
                .Include(q => q.CreatedByEmployee)
                .Include(q => q.Order)
                .Include(q => q.Invoice)
                .Include(q => q.QuotationItems)
                .Include(q => q.History).ThenInclude(h => h.ChangedByEmployee)
                .FirstOrDefaultAsync(q => q.Id == id);
    }
}