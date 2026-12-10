using System.Security.Claims;
using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccountController : Controller
    {
        private readonly AssetXDbContext _db;

        public AccountController(AssetXDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        [ActionName("SignIn")]
        public IActionResult SignInPage(string? returnUrl)
        {
            if (User.IsInRole(AdminAudit.AdminRole)) return RedirectAfterSignIn(returnUrl);
            return View("SignIn", new AdminSignInViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("SignIn")]
        public async Task<IActionResult> SignInPost([Bind(Prefix = "Form")] AdminSignInForm form, string? returnUrl)
        {
            var model = new AdminSignInViewModel { Form = form, ReturnUrl = returnUrl };
            if (!ModelState.IsValid) return View("SignIn", model);

            var email = form.Email.Trim();
            var admin = await _db.Admins.FirstOrDefaultAsync(a => a.Email == email);
            if (admin == null || !Passwords.Verify(admin.PasswordHash, form.Password))
            {
                ModelState.AddModelError("Form.Password", "The email or password is incorrect.");
                return View("SignIn", model);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                new(ClaimTypes.Name, admin.Name),
                new(ClaimTypes.Email, admin.Email),
                new(ClaimTypes.Role, AdminAudit.AdminRole)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = false, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });
            return RedirectAfterSignIn(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("SignOut")]
        public async Task<IActionResult> SignOutPost()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("SignIn");
        }

        private IActionResult RedirectAfterSignIn(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) && returnUrl.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
                return LocalRedirect(returnUrl);
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }
    }
}
