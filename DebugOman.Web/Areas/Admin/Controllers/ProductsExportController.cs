using AutoMapper;
using DebugOman.Application.Interfaces;
using DebugOman.Application.ViewModels.Products;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace DebugOman.Web.Areas.Admin.Controllers.Products
{
    public class ProductsExportController : ProductsBaseController
    {
        public ProductsExportController(
    IProductCoreService productCoreService,
            IInventoryService inventoryService,
            IProductImageService imageService,
            IProductRatingService ratingService,
            IProductVariantService variantService,
            IProductTagService tagService,
            IProductFeatureService featureService,
            IProductPricingService pricingService,
            IProductSupplierService productSupplierService,
            ICategoryService categoryService,
            IBrandService brandService,
            ISupplierService supplierService,
            IAuditLogService auditLogService,
            IMapper mapper,
            IWebHostEnvironment webHostEnvironment,
            ILogger<ProductsBaseController> logger)
            : base(productCoreService, inventoryService, imageService, ratingService,
                  variantService, tagService, pricingService, productSupplierService,
                  categoryService, brandService, supplierService, auditLogService,
                  mapper, webHostEnvironment, logger, featureService)
        {
        }
        [HttpGet]
        public async Task<IActionResult> Export(string format = "csv", string? search = null, int? categoryId = null, int? brandId = null)
        {
            var products = await _productCoreService.GetAllFilteredAsync(search, categoryId, brandId);
            var productsList = products.ToList();

            if (!productsList.Any())
            {
                TempData["ErrorMessage"] = "No products found to export.";
                return RedirectToAction("Index", "ProductsCRUD");
            }

            await _auditLogService.LogExportAsync(GetCurrentUserId(), GetCurrentUserName(), "Product", format.ToUpper());

            if (format.ToLower() == "excel")
            {
                var excelData = await GenerateExcelExport(productsList);
                return File(excelData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Products_{DateTime.Now:yyyyMMdd}.xlsx");
            }

            var csv = GenerateCsvExport(productsList);
            var bytes = Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", $"Products_{DateTime.Now:yyyyMMdd}.csv");
        }

        private string GenerateCsvExport(IEnumerable<ProductViewModel> products)
        {
            var csv = new StringBuilder();
            csv.AppendLine("ID,SKU,Name,Price,CompareAtPrice,Discount%,Category,Brand,Stock,Status,Published,Featured,CreatedAt");

            foreach (var product in products)
            {
                var safeName = product.Name?.Replace("\"", "\"\"") ?? "";
                var safeSku = product.Sku?.Replace("\"", "\"\"") ?? "";
                var safeCategory = product.CategoryName?.Replace("\"", "\"\"") ?? "";
                var safeBrand = product.BrandName?.Replace("\"", "\"\"") ?? "";

                csv.AppendLine($"\"{product.Id}\",\"{safeSku}\",\"{safeName}\",{product.Price},{product.CompareAtPrice},{product.DiscountPercentage},\"{safeCategory}\",\"{safeBrand}\",{product.StockQuantity ?? 0},\"{(product.IsActive ? "Active" : "Inactive")}\",\"{(product.IsPublished ? "Published" : "Draft")}\",\"{(product.IsFeatured ? "Yes" : "No")}\",\"{product.CreatedAt:yyyy-MM-dd HH:mm:ss}\"");
            }

            return csv.ToString();
        }

        private async Task<byte[]> GenerateExcelExport(IEnumerable<ProductViewModel> products)
        {
            var csv = GenerateCsvExport(products);
            return Encoding.UTF8.GetBytes(csv);
        }
    }
}