using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class CouponsController : Controller
    {
        private readonly ICouponService _couponService;
        private readonly ILogger<CouponsController> _logger;

        public CouponsController(ICouponService couponService, ILogger<CouponsController> logger)
        {
            _couponService = couponService;
            _logger = logger;
        }

        // ============================================================
        // الصفحة الرئيسية
        // ============================================================
        public async Task<IActionResult> Index(int page = 1, int pageSize = 20, string? search = null, bool? isActive = null)
        {
            var result = await _couponService.GetPagedAsync(page, pageSize, search, isActive);
            ViewBag.SearchTerm = search;
            ViewBag.IsActiveFilter = isActive;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            return View(result);
        }

        // ============================================================
        // إنشاء قسيمة جديدة
        // ============================================================
        public IActionResult Create()
        {
            var coupon = new Coupon
            {
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddMonths(1),
                DiscountType = DiscountType.Percentage,
                DiscountValue = 10,
                Scope = CouponScope.AllProducts,
                IsActive = true
            };
            return View(coupon);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Coupon coupon)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    await _couponService.CreateAsync(coupon);
                    TempData["Success"] = "Coupon created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(coupon);
        }

        // ============================================================
        // تعديل قسيمة
        // ============================================================
        public async Task<IActionResult> Edit(int id)
        {
            var coupon = await _couponService.GetByIdAsync(id);
            if (coupon == null)
            {
                return NotFound();
            }
            return View(coupon);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Coupon coupon)
        {
            if (id != coupon.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _couponService.UpdateAsync(coupon);
                    TempData["Success"] = "Coupon updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }
            return View(coupon);
        }

        // ============================================================
        // تفاصيل القسيمة
        // ============================================================
        public async Task<IActionResult> Details(int id)
        {
            var coupon = await _couponService.GetByIdAsync(id);
            if (coupon == null)
            {
                return NotFound();
            }
            ViewBag.UsageCount = await _couponService.GetUsageCountAsync(id);
            return View(coupon);
        }

        // ============================================================
        // حذف قسيمة
        // ============================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var success = await _couponService.SoftDeleteAsync(id);
            if (success)
            {
                TempData["Success"] = "Coupon deleted successfully!";
            }
            else
            {
                TempData["Error"] = "Failed to delete coupon.";
            }
            return RedirectToAction(nameof(Index));
        }

        // ============================================================
        // تبديل الحالة (تفعيل/تعطيل)
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var success = await _couponService.ToggleStatusAsync(id);
            return Json(new { success, message = success ? "Status updated" : "Failed to update status" });
        }

        // ============================================================
        // الإحصائيات
        // ============================================================
        public async Task<IActionResult> Statistics()
        {
            var stats = await _couponService.GetStatisticsAsync();
            return View(stats);
        }

        // ============================================================
        // تصدير البيانات
        // ============================================================
        public async Task<IActionResult> Export()
        {
            var csv = await _couponService.ExportToCsvAsync();
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"coupons_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        }

        // ============================================================
        // API: التحقق من صحة القسيمة (للاستخدام في السلة)
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> ValidateCoupon([FromBody] ValidateCouponRequest request)
        {
            var result = await _couponService.ValidateCouponAsync(request.Code, request.OrderAmount, request.UserId);

            if (result.IsValid)
            {
                return Ok(new
                {
                    success = true,
                    discountAmount = result.DiscountAmount,
                    couponId = result.Coupon?.Id,
                    message = $"Coupon applied! You saved {result.DiscountAmount:C}"
                });
            }

            return BadRequest(new { success = false, message = result.ErrorMessage });
        }
    }

    public class ValidateCouponRequest
    {
        public string Code { get; set; } = string.Empty;
        public decimal OrderAmount { get; set; }
        public string? UserId { get; set; }
    }
}