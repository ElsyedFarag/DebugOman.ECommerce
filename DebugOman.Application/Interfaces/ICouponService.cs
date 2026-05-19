using DebugOman.Domain.Entities;

namespace DebugOman.Application.Interfaces
{
    public interface ICouponService
    {
        Task<Coupon?> GetByIdAsync(int id);
        Task<Coupon?> GetByCodeAsync(string code);
        Task<IEnumerable<Coupon>> GetAllAsync();
        Task<IEnumerable<Coupon>> GetActiveCouponsAsync();
        Task<PagedResult<Coupon>> GetPagedAsync(int page, int pageSize, string? search = null, bool? isActive = null);

        Task<Coupon> CreateAsync(Coupon coupon);
        Task<Coupon> UpdateAsync(Coupon coupon);
        Task<bool> DeleteAsync(int id);
        Task<bool> SoftDeleteAsync(int id);

        Task<CouponValidationResult> ValidateCouponAsync(string code, decimal orderAmount, string? userId = null);
        Task<decimal> CalculateDiscountAsync(Coupon coupon, decimal orderAmount);

        Task<bool> ApplyCouponAsync(int couponId, string userId, string userEmail, decimal discountAmount, decimal orderAmount, int? orderId = null);

        Task<CouponStatistics> GetStatisticsAsync();
        Task<int> GetUsageCountAsync(int couponId);
        Task<bool> IsCouponValidForUserAsync(int couponId, string userId);

        Task<bool> ToggleStatusAsync(int id);
        Task<bool> ActivateAsync(int id);
        Task<bool> DeactivateAsync(int id);

        Task<string> ExportToCsvAsync();
        Task<byte[]> ExportToExcelAsync();
    }

    public class CouponValidationResult
    {
        public bool IsValid { get; set; }
        public string? ErrorMessage { get; set; }
        public Coupon? Coupon { get; set; }
        public decimal DiscountAmount { get; set; }
    }

    public class CouponStatistics
    {
        public int TotalCoupons { get; set; }
        public int ActiveCoupons { get; set; }
        public int ExpiredCoupons { get; set; }
        public int TotalUsages { get; set; }
        public decimal TotalDiscountGiven { get; set; }
        public decimal AverageDiscount { get; set; }
        public Coupon? MostUsedCoupon { get; set; }
    }

    public class PagedResult<T>
    {
        public IEnumerable<T> Items { get; set; } = new List<T>();
        public int TotalCount { get; set; }
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
        public bool HasPreviousPage => PageNumber > 1;
        public bool HasNextPage => PageNumber < TotalPages;
    }
}