using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DebugOman.Application.Services
{
    public class CouponService : ICouponService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IQueryable<Coupon> _coupons;
        private readonly IQueryable<CouponUsage> _usages;

        public CouponService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
            _coupons = _unitOfWork.Repository<Coupon>().Query();
            _usages = _unitOfWork.Repository<CouponUsage>().Query();
        }

        public async Task<Coupon?> GetByIdAsync(int id)
        {
            return await _coupons
                .AsNoTracking()
                .Include(x => x.Product)
                .Include(x => x.Category)
                .FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task<Coupon?> GetByCodeAsync(string code)
        {
            return await _coupons
                 .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Code.ToUpper() == code.ToUpper() && !x.IsDeleted);
        }

        public async Task<IEnumerable<Coupon>> GetAllAsync()
        {
            return await _coupons
                .Where(x => !x.IsDeleted)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();
        }

        public async Task<IEnumerable<Coupon>> GetActiveCouponsAsync()
        {
            var now = DateTime.UtcNow;
            return await _coupons
                .Where(x => !x.IsDeleted
                    && x.IsActive
                    && x.StartDate <= now
                    && (!x.EndDate.HasValue || x.EndDate >= now)
                    && (x.UsageLimit == 0 || x.UsedCount < x.UsageLimit))
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();
        }

        public async Task<PagedResult<Coupon>> GetPagedAsync(int page, int pageSize, string? search = null, bool? isActive = null)
        {
            var query = _coupons.Where(x => !x.IsDeleted);

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(x => x.Code.Contains(search) || x.Name.Contains(search));
            }

            if (isActive.HasValue)
            {
                var now = DateTime.UtcNow;
                if (isActive.Value)
                {
                    query = query.Where(x => x.IsActive
                        && x.StartDate <= now
                        && (!x.EndDate.HasValue || x.EndDate >= now)
                        && (x.UsageLimit == 0 || x.UsedCount < x.UsageLimit));
                }
                else
                {
                    query = query.Where(x => !x.IsActive
                        || x.StartDate > now
                        || (x.EndDate.HasValue && x.EndDate < now)
                        || (x.UsageLimit > 0 && x.UsedCount >= x.UsageLimit));
                }
            }

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PagedResult<Coupon>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize = pageSize
            };
        }

        public async Task<Coupon> CreateAsync(Coupon coupon)
        {
            // التأكد من أن الكود فريد
            var existing = await GetByCodeAsync(coupon.Code);
            if (existing != null)
            {
                throw new InvalidOperationException($"Coupon with code '{coupon.Code}' already exists.");
            }

            coupon.Code = coupon.Code.ToUpper().Trim();
            coupon.CreatedAt = DateTime.UtcNow;

            await _unitOfWork.Repository<Coupon>().AddAsync(coupon);
            await _unitOfWork.SaveChangesAsync();

            return coupon;
        }

        public async Task<Coupon> UpdateAsync(Coupon coupon)
        {
            var existing = await GetByIdAsync(coupon.Id);
            if (existing == null)
            {
                throw new InvalidOperationException("Coupon not found.");
            }

            // التحقق من فريدية الكود (إذا تغير)
            if (existing.Code != coupon.Code)
            {
                var codeExists = await GetByCodeAsync(coupon.Code);
                if (codeExists != null && codeExists.Id != coupon.Id)
                {
                    throw new InvalidOperationException($"Coupon with code '{coupon.Code}' already exists.");
                }
            }

            coupon.Code = coupon.Code.ToUpper().Trim();
            coupon.UpdatedAt = DateTime.UtcNow;
            coupon.CreatedAt = existing.CreatedAt;

            _unitOfWork.Repository<Coupon>().Update(coupon);
            await _unitOfWork.SaveChangesAsync();

            return coupon;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var coupon = await GetByIdAsync(id);
            if (coupon == null) return false;

            _unitOfWork.Repository<Coupon>().Delete(coupon);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            var coupon = await GetByIdAsync(id);
            if (coupon == null) return false;

            coupon.IsDeleted = true;
            coupon.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Repository<Coupon>().Update(coupon);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<CouponValidationResult> ValidateCouponAsync(string code, decimal orderAmount, string? userId = null)
        {
            var result = new CouponValidationResult { IsValid = false };
            var coupon = await GetByCodeAsync(code);

            if (coupon == null)
            {
                result.ErrorMessage = "Invalid coupon code.";
                return result;
            }

            // التحقق من الحالة
            if (!coupon.IsActive)
            {
                result.ErrorMessage = "This coupon is inactive.";
                return result;
            }

            if (coupon.IsDeleted)
            {
                result.ErrorMessage = "This coupon is no longer available.";
                return result;
            }

            // التحقق من الصلاحية
            var now = DateTime.UtcNow;
            if (coupon.StartDate > now)
            {
                result.ErrorMessage = $"This coupon is not valid until {coupon.StartDate:yyyy-MM-dd}.";
                return result;
            }

            if (coupon.EndDate.HasValue && coupon.EndDate < now)
            {
                result.ErrorMessage = "This coupon has expired.";
                return result;
            }

            // التحقق من عدد الاستخدامات
            if (coupon.UsageLimit > 0 && coupon.UsedCount >= coupon.UsageLimit)
            {
                result.ErrorMessage = "This coupon has reached its usage limit.";
                return result;
            }

            // التحقق من الحد الأدنى للطلب
            if (coupon.MinimumOrderAmount.HasValue && orderAmount < coupon.MinimumOrderAmount.Value)
            {
                result.ErrorMessage = $"Minimum order amount of {coupon.MinimumOrderAmount.Value:C} required.";
                return result;
            }

            // التحقق من المستخدم (إذا كان مطلوباً)
            if (!string.IsNullOrEmpty(userId))
            {
                if (coupon.IsFirstOrderOnly)
                {
                    var hasOrders = await _usages.AnyAsync(x => x.UserId == userId);
                    if (hasOrders)
                    {
                        result.ErrorMessage = "This coupon is for first order only.";
                        return result;
                    }
                }

                if (coupon.UsageLimitPerUser.HasValue)
                {
                    var userUsageCount = await _usages.CountAsync(x => x.CouponId == coupon.Id && x.UserId == userId);
                    if (userUsageCount >= coupon.UsageLimitPerUser.Value)
                    {
                        result.ErrorMessage = $"You have reached the usage limit for this coupon ({coupon.UsageLimitPerUser.Value} time(s)).";
                        return result;
                    }
                }
            }

            result.IsValid = true;
            result.Coupon = coupon;
            result.DiscountAmount = await CalculateDiscountAsync(coupon, orderAmount);

            return result;
        }

        public async Task<decimal> CalculateDiscountAsync(Coupon coupon, decimal orderAmount)
        {
            decimal discount = 0;

            if (coupon.DiscountType == DiscountType.Percentage)
            {
                discount = orderAmount * (coupon.DiscountValue / 100);
            }
            else // FixedAmount
            {
                discount = coupon.DiscountValue;
            }

            // تطبيق الحد الأقصى للخصم
            if (coupon.MaximumDiscountAmount.HasValue && discount > coupon.MaximumDiscountAmount.Value)
            {
                discount = coupon.MaximumDiscountAmount.Value;
            }

            // منع الخصم السلبي
            if (discount < 0) discount = 0;
            if (discount > orderAmount) discount = orderAmount;

            return discount;
        }

        public async Task<bool> ApplyCouponAsync(int couponId, string userId, string userEmail, decimal discountAmount, decimal orderAmount, int? orderId = null)
        {
            var coupon = await GetByIdAsync(couponId);
            if (coupon == null) return false;

            var usage = new CouponUsage
            {
                CouponId = couponId,
                UserId = userId,
                UserEmail = userEmail,
                DiscountAmount = discountAmount,
                OrderAmount = orderAmount,
                OrderId = orderId,
                UsedAt = DateTime.UtcNow
            };

            coupon.UsedCount++;

            await _unitOfWork.Repository<CouponUsage>().AddAsync(usage);
            _unitOfWork.Repository<Coupon>().Update(coupon);
            await _unitOfWork.SaveChangesAsync();

            return true;
        }

        public async Task<CouponStatistics> GetStatisticsAsync()
        {
            var now = DateTime.UtcNow;
            var allCoupons = await _coupons.Where(x => !x.IsDeleted).ToListAsync();
            var activeCoupons = allCoupons.Count(x => x.IsActive
                && x.StartDate <= now
                && (!x.EndDate.HasValue || x.EndDate >= now)
                && (x.UsageLimit == 0 || x.UsedCount < x.UsageLimit));

            var expiredCoupons = allCoupons.Count(x => x.EndDate.HasValue && x.EndDate < now);
            var usages = await _usages.ToListAsync();
            var totalUsages = usages.Count;
            var totalDiscountGiven = usages.Sum(x => x.DiscountAmount);

            var mostUsedCoupon = usages
                .GroupBy(x => x.CouponId)
                .Select(g => new { CouponId = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .FirstOrDefault();

            Coupon? mostUsedCouponEntity = null;
            if (mostUsedCoupon != null)
            {
                mostUsedCouponEntity = await GetByIdAsync(mostUsedCoupon.CouponId);
            }

            return new CouponStatistics
            {
                TotalCoupons = allCoupons.Count,
                ActiveCoupons = activeCoupons,
                ExpiredCoupons = expiredCoupons,
                TotalUsages = totalUsages,
                TotalDiscountGiven = totalDiscountGiven,
                AverageDiscount = totalUsages > 0 ? totalDiscountGiven / totalUsages : 0,
                MostUsedCoupon = mostUsedCouponEntity
            };
        }

        public async Task<int> GetUsageCountAsync(int couponId)
        {
            return await _usages.CountAsync(x => x.CouponId == couponId);
        }

        public async Task<bool> IsCouponValidForUserAsync(int couponId, string userId)
        {
            var coupon = await GetByIdAsync(couponId);
            if (coupon == null) return false;

            if (coupon.UsageLimitPerUser.HasValue)
            {
                var userUsageCount = await _usages.CountAsync(x => x.CouponId == couponId && x.UserId == userId);
                if (userUsageCount >= coupon.UsageLimitPerUser.Value)
                {
                    return false;
                }
            }

            if (coupon.IsFirstOrderOnly)
            {
                var hasOrders = await _usages.AnyAsync(x => x.UserId == userId);
                if (hasOrders) return false;
            }

            return true;
        }

        public async Task<bool> ToggleStatusAsync(int id)
        {
            var coupon = await GetByIdAsync(id);
            if (coupon == null) return false;

            coupon.IsActive = !coupon.IsActive;
            coupon.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Repository<Coupon>().Update(coupon);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ActivateAsync(int id)
        {
            var coupon = await GetByIdAsync(id);
            if (coupon == null) return false;

            coupon.IsActive = true;
            coupon.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Repository<Coupon>().Update(coupon);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeactivateAsync(int id)
        {
            var coupon = await GetByIdAsync(id);
            if (coupon == null) return false;

            coupon.IsActive = false;
            coupon.UpdatedAt = DateTime.UtcNow;
            _unitOfWork.Repository<Coupon>().Update(coupon);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<string> ExportToCsvAsync()
        {
            var coupons = await GetAllAsync();
            var sb = new System.Text.StringBuilder();

            sb.AppendLine("Code,Name,DiscountType,DiscountValue,MinimumOrderAmount,StartDate,EndDate,UsageLimit,UsedCount,IsActive,Scope");

            foreach (var coupon in coupons)
            {
                sb.AppendLine($"\"{coupon.Code}\",\"{coupon.Name}\",{coupon.DiscountType},{coupon.DiscountValue},{coupon.MinimumOrderAmount},{coupon.StartDate:yyyy-MM-dd},{coupon.EndDate?.ToString("yyyy-MM-dd")},{coupon.UsageLimit},{coupon.UsedCount},{coupon.IsActive},{coupon.Scope}");
            }

            return sb.ToString();
        }

        public async Task<byte[]> ExportToExcelAsync()
        {
            var coupons = await GetAllAsync();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Code\tName\tDiscountType\tDiscountValue\tMinimumOrderAmount\tStartDate\tEndDate\tUsageLimit\tUsedCount\tIsActive");

            foreach (var coupon in coupons)
            {
                sb.AppendLine($"{coupon.Code}\t{coupon.Name}\t{coupon.DiscountType}\t{coupon.DiscountValue}\t{coupon.MinimumOrderAmount}\t{coupon.StartDate:yyyy-MM-dd}\t{coupon.EndDate?.ToString("yyyy-MM-dd")}\t{coupon.UsageLimit}\t{coupon.UsedCount}\t{coupon.IsActive}");
            }

            return System.Text.Encoding.UTF8.GetBytes(sb.ToString());
        }
    }
}