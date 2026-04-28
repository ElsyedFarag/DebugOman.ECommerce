using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using DebugOman.Application.ViewModels.Accounts;
using DebugOman.Application.Helpers.Constants;

namespace DebugOman.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager; 

        public AccountController(
            UserManager<IdentityUser> userManager,
            SignInManager<IdentityUser> signInManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
        }

        // ==================== REGISTER ACTIONS ====================

        [HttpGet]
        public IActionResult Register()
        {
            // إذا كان المستخدم مسجل دخوله، حوله للصفحة الرئيسية
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                // التحقق من وجود المستخدم بنفس الاسم أو الإيميل
                var existingUser = await _userManager.FindByNameAsync(model.Username);
                if (existingUser != null)
                {
                    ModelState.AddModelError("Username", "This username is already taken");
                    return View(model);
                }

                var existingEmail = await _userManager.FindByEmailAsync(model.Email);
                if (existingEmail != null)
                {
                    ModelState.AddModelError("Email", "This email is already registered");
                    return View(model);
                }

                // إنشاء مستخدم جديد
                var user = new IdentityUser
                {
                    UserName = model.Username,
                    Email = model.Email,
                    EmailConfirmed = false 
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    if (_roleManager != null && await _roleManager.RoleExistsAsync(RoleConst.Customer))
                    {
                        await _userManager.AddToRoleAsync(user, RoleConst.Customer);
                    }

                    await _signInManager.SignInAsync(user, isPersistent: false);

                  
                    TempData["SuccessMessage"] = "Account created successfully! Welcome!";
                    return RedirectToAction("Index", "Home");
                }

                // إضافة أخطاء إنشاء المستخدم
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // ==================== LOGIN ACTIONS ====================

        [HttpGet]
        public IActionResult Login(string returnUrl = null)
        {
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // محاولة تسجيل الدخول
            var result = await _signInManager.PasswordSignInAsync(
                model.Username,
                model.Password,
                isPersistent: model.RememberMe,
                lockoutOnFailure: true
            );

            if (result.Succeeded)
            {
                // تحديث آخر وقت تسجيل دخول (اختياري)
                var user = await _userManager.FindByNameAsync(model.Username);
                if (user != null)
                {
                    // يمكنك إضافة حقل LastLoginDate للمستخدم
                    // user.LastLoginDate = DateTime.Now;
                    // await _userManager.UpdateAsync(user);
                }

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Your account is locked out. Please try again later.");
            }
            else if (result.IsNotAllowed)
            {
                ModelState.AddModelError(string.Empty, "Login not allowed. Please confirm your email.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid username or password.");
            }

            return View(model);
        }

        // ==================== LOGOUT ACTION ====================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            return RedirectToAction("Login", "Account");
        }

        // ==================== ACCESS DENIED ====================

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}