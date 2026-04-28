using DebugOman.Application.Interfaces;
using DebugOman.Domain.Entities;
using Microsoft.AspNetCore.Mvc;

namespace DebugOman.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class PaymentMethodsController : Controller
    {
        private readonly IPaymentMethodService _paymentMethodService;

        public PaymentMethodsController(IPaymentMethodService paymentMethodService)
        {
            _paymentMethodService = paymentMethodService;
        }

        public async Task<IActionResult> Index()
        {
            var methods = await _paymentMethodService.GetAllPaymentMethodsAsync();

            return View(methods);
        }


        [HttpGet]
        public async Task<IActionResult> Create()
        {
            return View(new PaymentMethod
            {
                IsActive = true,
                DisplayOrder = 0
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PaymentMethod paymentMethod)
        {

            if (ModelState.IsValid)
            {
                try
                {
                    var newMethod = await _paymentMethodService.CreatePaymentMethodAsync(paymentMethod);


                    TempData["Success"] = $"Payment method '{newMethod.Name}' created successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            return View(paymentMethod);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var method = await _paymentMethodService.GetPaymentMethodByIdAsync(id);
            if (method == null)
                return NotFound();

            return View(method);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, PaymentMethod paymentMethod)
        {

            if (id != paymentMethod.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    var oldMethod = await _paymentMethodService.GetPaymentMethodByIdAsync(id);
                    var updatedMethod = await _paymentMethodService.UpdatePaymentMethodAsync(paymentMethod);


                    TempData["Success"] = $"Payment method '{updatedMethod.Name}' updated successfully!";
                    return RedirectToAction(nameof(Index));
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            return View(paymentMethod);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var method = await _paymentMethodService.GetPaymentMethodByIdAsync(id);
                var result = await _paymentMethodService.DeletePaymentMethodAsync(id);

                if (result)
                {
                    TempData["Success"] = $"Payment method '{method?.Name}' deleted successfully!";
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }
    }
}
