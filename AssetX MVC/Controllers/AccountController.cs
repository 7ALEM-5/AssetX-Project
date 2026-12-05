using System.Security.Claims;
using System.Security.Cryptography;
using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Controllers
{
    public class AccountController : Controller
    {
        private readonly AssetXDbContext _db;
        private readonly NotificationService _notifications;

        public AccountController(AssetXDbContext db, NotificationService notifications)
        {
            _db = db;
            _notifications = notifications;
        }

        [HttpGet]
        [ActionName("SignIn")]
        public IActionResult SignInPage(string? tab, string? returnUrl)
        {
            if (User.IsInRole(CurrentCompany.CompanyRole)) return RedirectAfterSignIn(returnUrl);
            return View("SignIn", new AuthPageViewModel { Tab = tab == "register" ? "register" : "signin", ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("SignIn")]
        public async Task<IActionResult> SignInPost([Bind(Prefix = "SignIn")] SignInForm form, string? returnUrl)
        {
            var page = new AuthPageViewModel { Tab = "signin", ReturnUrl = returnUrl, SignIn = form };
            if (!ModelState.IsValid) return View("SignIn", page);

            var email = form.Email.Trim();
            var company = await _db.Companies.FirstOrDefaultAsync(c => c.Email == email);
            if (company == null || !Passwords.Verify(company.PasswordHash, form.Password))
            {
                ModelState.AddModelError("SignIn.Password", "The email or password is incorrect.");
                return View("SignIn", page);
            }

            if (!company.EmailVerified)
            {
                page.UnconfirmedEmail = company.Email;
                return View("SignIn", page);
            }

            if (company.VerificationStatus == VerificationStatus.Suspended)
            {
                ModelState.AddModelError("SignIn.Email", "This company account is suspended. Contact AssetX support to restore access.");
                return View("SignIn", page);
            }

            await SignInCompanyAsync(company, form.RememberMe);
            return RedirectAfterSignIn(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register([Bind(Prefix = "Register")] RegisterForm form)
        {
            var page = new AuthPageViewModel { Tab = "register", Register = form };
            var email = (form.Email ?? "").Trim();
            if (ModelState.IsValid && await _db.Companies.AnyAsync(c => c.Email == email))
                ModelState.AddModelError("Register.Email", "A company with this email already exists. Sign in instead.");
            if (!ModelState.IsValid) return View("SignIn", page);

            var company = new Company
            {
                Name = form.CompanyName.Trim(),
                Email = email,
                Phone = form.Phone.Trim(),
                Address = form.Address.Trim(),
                PasswordHash = Passwords.Hash(form.Password),
                CreatedDate = DateTime.Now,
                EmailVerified = false,
                VerificationStatus = VerificationStatus.Unverified
            };
            IssueToken(company);
            _db.Companies.Add(company);
            await _db.SaveChangesAsync();

            TempData["ConfirmUrl"] = ConfirmUrl(company);
            return RedirectToAction(nameof(CheckEmail), new { email = company.Email });
        }

        [HttpGet]
        public IActionResult CheckEmail(string email)
        {
            return View(new CheckEmailViewModel { Email = email, ConfirmUrl = TempData["ConfirmUrl"] as string ?? "" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendConfirmation(string email)
        {
            var company = await _db.Companies.FirstOrDefaultAsync(c => c.Email == email);
            if (company != null && !company.EmailVerified)
            {
                IssueToken(company);
                await _db.SaveChangesAsync();
                TempData["ConfirmUrl"] = ConfirmUrl(company);
            }
            return RedirectToAction(nameof(CheckEmail), new { email });
        }

        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string? token)
        {
            var model = new ConfirmEmailViewModel();
            if (string.IsNullOrWhiteSpace(token)) return View(model);

            var company = await _db.Companies.FirstOrDefaultAsync(c => c.VerificationToken == token);
            if (company == null) return View(model);

            model.Email = company.Email;
            model.CompanyName = company.Name;
            if (company.TokenExpiry < DateTime.Now)
            {
                model.Expired = true;
                return View(model);
            }

            company.EmailVerified = true;
            company.VerificationToken = null;
            company.TokenExpiry = null;
            _notifications.Add(company.Id, NotificationTypes.Account,
                "Your email is confirmed. An AssetX admin will now review your company details before you can buy, sell or bid.");
            await _db.SaveChangesAsync();

            model.Success = true;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("SignOut")]
        public async Task<IActionResult> SignOutPost()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        private async Task SignInCompanyAsync(Company company, bool remember)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, company.Id.ToString()),
                new(ClaimTypes.Name, company.Name),
                new(ClaimTypes.Email, company.Email),
                new(ClaimTypes.Role, CurrentCompany.CompanyRole)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = remember });
        }

        private IActionResult RedirectAfterSignIn(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return LocalRedirect(returnUrl);
            return RedirectToAction("Index", "Marketplace");
        }

        private static void IssueToken(Company company)
        {
            company.VerificationToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
            company.TokenExpiry = DateTime.Now.AddHours(24);
        }

        private string ConfirmUrl(Company company) =>
            Url.Action(nameof(ConfirmEmail), "Account", new { token = company.VerificationToken }, Request.Scheme)!;
    }
}
