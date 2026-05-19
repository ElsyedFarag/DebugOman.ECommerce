using DebugOman.Application.DTOs.Quotations;
using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using DebugOman.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class QuotationService : IQuotationService
    {
        private readonly IUnitOfWork _unitOfWork;

        public QuotationService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<Quotation> CreateQuotationAsync(CreateQuotationDto dto, int employeeId)
        {
            int? customerId = dto.CustomerId;

            if (dto.IsNewCustomer && !string.IsNullOrWhiteSpace(dto.NewCustomerName))
            {
                var customerRepository = _unitOfWork.Repository<Customer>();

                var fullName = dto.NewCustomerName.Trim();

                var nameParts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                var firstName = nameParts.FirstOrDefault() ?? string.Empty;

                var lastName = nameParts.Length > 1
                    ? string.Join(" ", nameParts.Skip(1))
                    : string.Empty;

                var customer = await customerRepository.FirstOrDefaultAsync(
                    x => x.Email == dto.NewCustomerEmail);

                if (customer is not null)
                {
                    customer.FirstName = firstName;
                    customer.LastName = lastName;
                    customer.Address = dto.NewCustomerAddress;
                    customer.PhoneNumber = dto.NewCustomerPhone;

                    customerRepository.Update(customer);

                    customerId = customer.Id;
                }
                else
                {
                    var newCustomer = new Customer
                    {
                        FirstName = firstName,
                        LastName = lastName,
                        Email = dto.NewCustomerEmail,
                        PhoneNumber = dto.NewCustomerPhone,
                        Address = dto.NewCustomerAddress,
                        CreatedAt = DateTime.UtcNow
                    };

                    await customerRepository.AddAsync(newCustomer);
                    await _unitOfWork.SaveChangesAsync();

                    customerId = newCustomer.Id;
                }

                await _unitOfWork.SaveChangesAsync();
            }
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
                QuotationItems = new List<QuotationItem>()
            };

            quotation.GenerateQuotationNumber();

            if (dto.TemplateId.HasValue)
            {
                var templateRepo = _unitOfWork.Repository<QuotationTemplate>();
                var template = await templateRepo.Query()
                    .Include(t => t.TemplateItems)
                    .FirstOrDefaultAsync(t => t.Id == dto.TemplateId.Value && t.IsActive);

                if (template != null)
                {
                    foreach (var templateItem in template.TemplateItems.OrderBy(t => t.SortOrder))
                    {
                        var item = new QuotationItem
                        {
                            IsManualProduct = templateItem.IsManualProduct,
                            ProductId = templateItem.ProductId,
                            ManualProductName = templateItem.ManualProductName,
                            ManualProductSku = templateItem.ManualProductSku,
                            ManualProductDescription = templateItem.ManualProductDescription,
                            Quantity = templateItem.DefaultQuantity,
                            UnitPrice = templateItem.UnitPrice,
                            LineDiscountPercentage = templateItem.LineDiscountPercentage,
                            Notes = templateItem.Notes,
                            CreatedAt = DateTime.UtcNow
                        };

                        quotation.QuotationItems.Add(item);
                    }
                }
            }

            foreach (var itemDto in dto.Items)
            {
                await AddQuotationItem(quotation, itemDto);
            }

            CalculateTotals(quotation);

            await _unitOfWork.Repository<Quotation>().AddAsync(quotation);
            await _unitOfWork.SaveChangesAsync();

            return await GetQuotationWithDetails(quotation.Id);
        }

        private async Task AddQuotationItem(Quotation quotation, CreateQuotationItemDto itemDto)
        {
            var item = new QuotationItem
            {
                Quantity = itemDto.Quantity,
                UnitPrice = itemDto.UnitPrice,
                SpecialPrice = itemDto.SpecialPrice,
                LineDiscountPercentage = itemDto.LineDiscountPercentage,
                Notes = itemDto.Notes,
                ExpectedDeliveryDays = itemDto.ExpectedDeliveryDays,
                EstimatedCostPerUnit = itemDto.EstimatedCostPerUnit,
                ProductImageUrl = itemDto.ProductImageUrl,
                CreatedAt = DateTime.UtcNow
            };

            if (itemDto.IsManualProduct)
            {
                item.IsManualProduct = true;
                item.ManualProductName = itemDto.ManualProductName;
                item.ManualProductSku = itemDto.ManualProductSku;
                item.ManualProductDescription = itemDto.ManualProductDescription;
                item.ProductId = null;

                var finalUnitPrice = itemDto.SpecialPrice ?? itemDto.UnitPrice;
                item.TotalPrice = finalUnitPrice * itemDto.Quantity;

                if (itemDto.LineDiscountPercentage > 0)
                {
                    var discountAmount = item.TotalPrice * (itemDto.LineDiscountPercentage / 100);
                    item.LineDiscountAmount = discountAmount;
                    item.TotalPrice -= discountAmount;
                }
            }
            else if (itemDto.ProductId.HasValue)
            {
                var productRepo = _unitOfWork.Repository<Product>();
                var product = await productRepo.GetByIdAsync(itemDto.ProductId.Value);

                if (product != null)
                {
                    item.ProductId = product.Id;
                    item.IsManualProduct = false;
                    item.ProductNameSnapshot = product.Name;
                    item.ProductSkuSnapshot = product.Sku;
                    item.ProductDescriptionSnapshot = product.ShortDescription;

                    if (!itemDto.SpecialPrice.HasValue && itemDto.UnitPrice == 0)
                    {
                        item.UnitPrice = product.HasActiveDiscount()
                            ? product.GetDiscountedPrice()
                            : product.Price;
                    }

                    var finalUnitPrice = itemDto.SpecialPrice ?? item.UnitPrice;
                    item.TotalPrice = finalUnitPrice * itemDto.Quantity;

                    if (itemDto.LineDiscountPercentage > 0)
                    {
                        var discountAmount = item.TotalPrice * (itemDto.LineDiscountPercentage / 100);
                        item.LineDiscountAmount = discountAmount;
                        item.TotalPrice -= discountAmount;
                    }
                }
                else
                {
                    throw new ArgumentException($"Product with ID {itemDto.ProductId} not found");
                }
            }
            else
            {
                throw new ArgumentException("Either ProductId or ManualProduct must be specified");
            }

            quotation.QuotationItems.Add(item);
        }

        private void CalculateTotals(Quotation quotation)
        {
            quotation.SubTotal = quotation.QuotationItems.Sum(i => i.TotalPrice);
            quotation.Discount = quotation.QuotationItems.Sum(i => i.LineDiscountAmount);

            var taxableAmount = quotation.SubTotal - quotation.Discount;
            quotation.Tax = taxableAmount * 0.05m;

            quotation.ShippingCost = quotation.SubTotal > 500 ? 0 : 25;

            quotation.TotalAmount = quotation.SubTotal - quotation.Discount + quotation.Tax + quotation.ShippingCost;

            if (quotation.SpecialDiscountPercentage > 0)
            {
                var specialDiscountAmount = quotation.TotalAmount * (quotation.SpecialDiscountPercentage / 100);
                quotation.TotalAmount -= specialDiscountAmount;
            }
        }

        public async Task<Quotation?> GetQuotationByIdAsync(int id)
        {
            return await GetQuotationWithDetails(id);
        }

        public async Task<Quotation?> GetQuotationByNumberAsync(string quotationNumber)
        {
            var repo = _unitOfWork.Repository<Quotation>();
            return await repo.Query()
                .Include(q => q.Customer)
                .Include(q => q.CreatedByEmployee)
                .Include(q => q.QuotationItems)
                .Include(q => q.History)
                    .ThenInclude(h => h.ChangedByEmployee)
                .FirstOrDefaultAsync(q => q.QuotationNumber == quotationNumber);
        }

        public async Task<IEnumerable<Quotation>> GetQuotationsByCustomerAsync(int customerId)
        {
            var repo = _unitOfWork.Repository<Quotation>();
            return await repo.Query()
                .Include(q => q.QuotationItems)
                .Where(q => q.CustomerId == customerId && !q.IsArchived)
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Quotation>> GetQuotationsByStatusAsync(QuotationStatus status)
        {
            var repo = _unitOfWork.Repository<Quotation>();
            return await repo.Query()
                .Include(q => q.Customer)
                .Include(q => q.QuotationItems)
                .Where(q => q.Status == status && !q.IsArchived)
                .OrderByDescending(q => q.CreatedAt)
                .ToListAsync();
        }

        public async Task<(IEnumerable<Quotation> Items, int TotalCount)> GetQuotationsPagedAsync(
            int page, int pageSize, QuotationStatus? status = null, string? searchTerm = null)
        {
            var repo = _unitOfWork.Repository<Quotation>();
            var query = repo.Query()
                .Include(q => q.Customer)
                .Include(q => q.QuotationItems)
                .Where(q => !q.IsArchived);

            if (status.HasValue)
            {
                query = query.Where(q => q.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(q => q.QuotationNumber.Contains(searchTerm) ||
                                        (q.Customer != null && (q.Customer.FirstName + " " + q.Customer.LastName).Contains(searchTerm)));
            }

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(q => q.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<Quotation> UpdateQuotationStatusAsync(
            int id,
            UpdateQuotationStatusDto dto,
            int employeeId)
        {
            var quotation = await GetQuotationWithDetails(id);

            if (quotation is null)
                throw new ArgumentException($"Quotation with ID {id} not found");

            if (quotation.History == null)
                quotation.History = new List<QuotationHistory>();

            var oldStatus = quotation.Status;

            if (oldStatus == dto.Status)
                return quotation; // no change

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

                case QuotationStatus.Approved:
                    break;

                case QuotationStatus.Viewed:
                case QuotationStatus.Negotiating:
                case QuotationStatus.Draft:
                default:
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

            _unitOfWork.Repository<Quotation>().Update(quotation);

            await _unitOfWork.SaveChangesAsync();

            return await GetQuotationWithDetails(id);
        }
        public async Task<Quotation> SendQuotationAsync(int id, int employeeId)
        {
            var quotation = await GetQuotationWithDetails(id);

            if (quotation.Status == QuotationStatus.Draft || quotation.Status == QuotationStatus.Negotiating)
            {
                return await UpdateQuotationStatusAsync(id, new UpdateQuotationStatusDto
                {
                    Status = QuotationStatus.Sent,
                    Notes = "Quotation sent to customer"
                }, employeeId);
            }

            throw new InvalidOperationException($"Cannot send quotation with status {quotation.Status}");
        }

        public async Task<Quotation> AddFollowUpAsync(int id, string notes, int employeeId)
        {
            var quotation = await GetQuotationWithDetails(id);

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

            _unitOfWork.Repository<Quotation>().Update(quotation);
            await _unitOfWork.SaveChangesAsync();

            return await GetQuotationWithDetails(id);
        }

        public async Task<Order> ConvertToOrderAsync(int quotationId, int employeeId)
        {
            var quotation = await GetQuotationWithDetails(quotationId);

            if (!quotation.CanBeConvertedToOrder())
            {
                throw new InvalidOperationException(
                    $"Quotation {quotation.QuotationNumber} cannot be converted to order.");
            }

            var order = new Order
            {
                OrderNumber = $"ORD-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}",
                Source = OrderSource.Quotation,
                CustomerId = quotation.CustomerId,
                CustomerName = quotation.Customer?.FirstName + " " + quotation.Customer?.LastName,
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
                OrderLines = new List<OrderLine>()
            };

            foreach (var quoteItem in quotation.QuotationItems)
            {
                var orderLine = new OrderLine
                {
                    Quantity = quoteItem.Quantity,
                    UnitPrice = quoteItem.UnitPrice,
                    TotalPrice = quoteItem.TotalPrice,
                    CreatedAt = DateTime.UtcNow
                };

                if (quoteItem.IsManualProduct)
                {
                    orderLine.ProductNameSnapshot = quoteItem.ManualProductName ?? "Manual Product";
                    orderLine.ProductId = null;
                }
                else
                {
                    orderLine.ProductId = quoteItem.ProductId;
                    orderLine.ProductNameSnapshot = quoteItem.ProductNameSnapshot ?? string.Empty;
                }

                order.OrderLines.Add(orderLine);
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

            var orderRepo = _unitOfWork.Repository<Order>();
            var quotationRepo = _unitOfWork.Repository<Quotation>();

            await orderRepo.AddAsync(order);
            await _unitOfWork.SaveChangesAsync();

            quotation.OrderId = order.Id;
            quotationRepo.Update(quotation);
            await _unitOfWork.SaveChangesAsync();

            return order;
        }

        public async Task<Invoice> ConvertToInvoiceAsync(int quotationId, int employeeId)
        {
            var quotation = await GetQuotationWithDetails(quotationId);

            if (!quotation.CanBeConvertedToInvoice())
            {
                throw new InvalidOperationException($"Quotation {quotation.QuotationNumber} cannot be converted to invoice");
            }

            Order order = null;
            if (!quotation.OrderId.HasValue)
            {
                order = await ConvertToOrderAsync(quotationId, employeeId);
            }
            else
            {
                var orderRepo = _unitOfWork.Repository<Order>();
                order = await orderRepo.GetByIdAsync(quotation.OrderId.Value);
            }

            var invoice = new Invoice
            {
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString().Substring(0, 4).ToUpper()}",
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
                InvoiceItems = new List<InvoiceItem>()
            };

            foreach (var quoteItem in quotation.QuotationItems)
            {
                var invoiceItem = new InvoiceItem
                {
                    Quantity = quoteItem.Quantity,
                    UnitPrice = quoteItem.UnitPrice,
                    TotalPrice = quoteItem.TotalPrice
                };

                if (quoteItem.IsManualProduct)
                {
                    invoiceItem.ProductNameSnapshot = quoteItem.ManualProductName ?? "Manual Product";
                    invoiceItem.ProductId = 0;
                }
                else
                {
                    invoiceItem.ProductId = quoteItem.ProductId.Value;
                    invoiceItem.ProductNameSnapshot = quoteItem.ProductNameSnapshot ?? string.Empty;
                }

                invoice.InvoiceItems.Add(invoiceItem);
            }

            quotation.Status = QuotationStatus.Converted;
            quotation.InvoiceId = invoice.Id;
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

            var invoiceRepo = _unitOfWork.Repository<Invoice>();
            var quotationRepo = _unitOfWork.Repository<Quotation>();

            await invoiceRepo.AddAsync(invoice);
            await _unitOfWork.SaveChangesAsync();

            quotation.InvoiceId = invoice.Id;
            quotationRepo.Update(quotation);
            await _unitOfWork.SaveChangesAsync();

            return invoice;
        }

        public async Task<bool> DeleteQuotationAsync(int id)
        {
            var quotation = await _unitOfWork.Repository<Quotation>().GetByIdAsync(id);

            if (quotation == null)
                return false;

            if (quotation.Status == QuotationStatus.Draft || quotation.Status == QuotationStatus.Rejected)
            {
                _unitOfWork.Repository<Quotation>().Delete(quotation);
                await _unitOfWork.SaveChangesAsync();
                return true;
            }

            throw new InvalidOperationException($"Cannot delete quotation with status {quotation.Status}");
        }

        public async Task<bool> ArchiveQuotationAsync(int id)
        {
            var quotation = await _unitOfWork.Repository<Quotation>().GetByIdAsync(id);

            if (quotation == null)
                return false;

            quotation.IsArchived = true;
            quotation.UpdatedAt = DateTime.UtcNow;

            _unitOfWork.Repository<Quotation>().Update(quotation);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<IEnumerable<Quotation>> GetExpiringQuotationsAsync(int daysThreshold = 7)
        {
            var expiryDate = DateTime.UtcNow.AddDays(daysThreshold);
            var repo = _unitOfWork.Repository<Quotation>();

            return await repo.Query()
                .Include(q => q.Customer)
                .Where(q => !q.IsArchived &&
                           q.Status == QuotationStatus.Sent &&
                           q.ValidUntil <= expiryDate &&
                           q.ValidUntil >= DateTime.UtcNow)
                .OrderBy(q => q.ValidUntil)
                .ToListAsync();
        }

        public async Task<QuotationStatisticsDto> GetQuotationStatisticsAsync(DateTime? fromDate = null, DateTime? toDate = null)
        {
            var repo = _unitOfWork.Repository<Quotation>();
            var query = repo.Query().Where(q => !q.IsArchived);

            if (fromDate.HasValue)
                query = query.Where(q => q.CreatedAt >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(q => q.CreatedAt <= toDate.Value);

            var quotations = await query.ToListAsync();

            var stats = new QuotationStatisticsDto
            {
                TotalQuotations = quotations.Count,
                DraftCount = quotations.Count(q => q.Status == QuotationStatus.Draft),
                SentCount = quotations.Count(q => q.Status == QuotationStatus.Sent),
                AcceptedCount = quotations.Count(q => q.Status == QuotationStatus.Accepted),
                RejectedCount = quotations.Count(q => q.Status == QuotationStatus.Rejected),
                ExpiredCount = quotations.Count(q => q.Status == QuotationStatus.Expired),
                ConvertedCount = quotations.Count(q => q.Status == QuotationStatus.Converted),
                TotalAmount = quotations.Sum(q => q.TotalAmount),
                AcceptedAmount = quotations.Where(q => q.Status == QuotationStatus.Accepted).Sum(q => q.TotalAmount),
                ConvertedAmount = quotations.Where(q => q.Status == QuotationStatus.Converted).Sum(q => q.TotalAmount),
                ConversionRate = quotations.Any() ? (double)quotations.Count(q => q.Status == QuotationStatus.Converted) / quotations.Count * 100 : 0
            };

            var respondedQuotations = quotations
                .Where(q => q.SentAt.HasValue &&
                           (q.Status == QuotationStatus.Accepted ||
                            q.Status == QuotationStatus.Converted ||
                            q.Status == QuotationStatus.Rejected))
                .ToList();

            if (respondedQuotations.Any())
            {
                var totalDays = respondedQuotations.Sum(q =>
                {
                    var responseDate = q.Status == QuotationStatus.Accepted || q.Status == QuotationStatus.Converted
                        ? (q.ConvertedToOrderAt ?? q.UpdatedAt ?? DateTime.UtcNow)
                        : q.RejectedAt ?? q.UpdatedAt ?? DateTime.UtcNow;

                    return (responseDate - q.SentAt.Value).TotalDays;
                });

                stats.AverageResponseTime = totalDays / respondedQuotations.Count;
            }

            return stats;
        }

        private async Task<Quotation?> GetQuotationWithDetails(int id)
        {
            var repo = _unitOfWork.Repository<Quotation>();
            return await repo.Query()
                .Include(q => q.Customer)
                .Include(q => q.CreatedByEmployee)
                .Include(q => q.Order)
                .Include(q => q.Invoice)
                .Include(q => q.QuotationItems)
                .Include(q => q.History)
                    .ThenInclude(h => h.ChangedByEmployee)
                .FirstOrDefaultAsync(q => q.Id == id);
        }
    }
}