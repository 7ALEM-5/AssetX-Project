using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Areas.Admin.Controllers
{
    public class CompaniesController : AdminController
    {
        private const string Target = "Company";

        private readonly AssetXDbContext _db;
        private readonly AdminAudit _audit;
        private readonly NotificationService _notifications;

        public CompaniesController(AssetXDbContext db, AdminAudit audit, NotificationService notifications)
        {
            _db = db;
            _audit = audit;
            _notifications = notifications;
        }

        public async Task<IActionResult> Index(string? status, string? q)
        {
            var all = _db.Companies.AsQueryable();
            var counts = await all.GroupBy(c => c.VerificationStatus).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();

            var filtered = all;
            if (Enum.TryParse<VerificationStatus>(status, out var s)) filtered = filtered.Where(c => c.VerificationStatus == s);
            else status = null;
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                filtered = filtered.Where(c => c.Name.Contains(term) || c.Email.Contains(term) || c.Address.Contains(term));
            }

            var model = new AdminCompaniesViewModel
            {
                Title = "Companies",
                Subtitle = "Every company on AssetX. Suspend accounts that break the marketplace rules.",
                Side = "Companies",
                Status = status,
                Q = q,
                Counts = counts.ToDictionary(c => c.Key.ToString(), c => c.Count),
                Rows = await filtered.OrderBy(c => c.Name).ToAdminRows().ToListAsync()
            };
            model.Counts["All"] = counts.Sum(c => c.Count);
            ViewData["Side"] = model.Side;
            return View(model);
        }

        public async Task<IActionResult> Verification()
        {
            var model = new AdminCompaniesViewModel
            {
                Title = "Company verification",
                Subtitle = "Companies waiting for review. Only verified companies can buy, sell, bid and quote.",
                Side = "Verification",
                QueueOnly = true,
                Rows = await _db.Companies
                    .Where(c => c.EmailVerified && AdminQueries.QueueStatuses.Contains(c.VerificationStatus))
                    .OrderBy(c => c.CreatedDate)
                    .ToAdminRows()
                    .ToListAsync()
            };
            ViewData["Side"] = model.Side;
            return View("Index", model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var model = await DetailsModel(id);
            if (model == null) return NotFound();
            return DetailsView(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var company = await _db.Companies.FindAsync(id);
            if (company == null) return NotFound();
            if (company.VerificationStatus is VerificationStatus.Verified or VerificationStatus.Suspended)
                return Back(id, "This company can't be approved in its current state.");
            if (!company.EmailVerified)
                return Back(id, "The company hasn't confirmed its email yet.");

            company.VerificationStatus = VerificationStatus.Verified;
            company.VerificationDate = DateTime.Now;
            company.VerifiedByAdminId = _audit.AdminId;
            company.RejectionReason = null;
            _notifications.Add(company.Id, NotificationTypes.Account,
                "Your company is verified. You can now list assets, buy, bid and send offers on AssetX.");
            _audit.Log(AdminActions.ApproveCompany, Target, company.Id);
            await _db.SaveChangesAsync();
            return Back(id, $"{company.Name} is verified.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Reject(int id, [Bind(Prefix = "Reason")] ReasonForm form) =>
            WithReason(id, form, "reject",
                c => AdminQueries.QueueStatuses.Contains(c.VerificationStatus),
                (c, reason) =>
                {
                    c.VerificationStatus = VerificationStatus.Rejected;
                    c.RejectionReason = reason;
                    _notifications.Add(c.Id, NotificationTypes.Account, $"Your company wasn't verified. Reason: {reason}");
                    _audit.Log(AdminActions.RejectCompany, Target, c.Id, reason);
                    return $"{c.Name} was rejected.";
                });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> RequestInfo(int id, [Bind(Prefix = "Reason")] ReasonForm form) =>
            WithReason(id, form, "info",
                c => AdminQueries.QueueStatuses.Contains(c.VerificationStatus),
                (c, reason) =>
                {
                    c.VerificationStatus = VerificationStatus.MoreInfoRequired;
                    c.RejectionReason = reason;
                    _notifications.Add(c.Id, NotificationTypes.Account, $"The AssetX admin needs more information to verify your company: {reason}");
                    _audit.Log(AdminActions.RequestCompanyInfo, Target, c.Id, reason);
                    return $"{c.Name} was asked for more information.";
                });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Suspend(int id, [Bind(Prefix = "Reason")] ReasonForm form) =>
            WithReason(id, form, "suspend",
                c => c.VerificationStatus != VerificationStatus.Suspended,
                (c, reason) =>
                {
                    c.VerificationStatus = VerificationStatus.Suspended;
                    c.SuspensionReason = reason;
                    _notifications.Add(c.Id, NotificationTypes.Account, $"Your company account was suspended. Reason: {reason}");
                    _audit.Log(AdminActions.SuspendCompany, Target, c.Id, reason);
                    return $"{c.Name} is suspended. Its listings and requests are hidden.";
                });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reinstate(int id)
        {
            var company = await _db.Companies.FindAsync(id);
            if (company == null) return NotFound();
            if (company.VerificationStatus != VerificationStatus.Suspended)
                return Back(id, "Only suspended companies can be reinstated.");

            company.VerificationStatus = company.VerificationDate.HasValue ? VerificationStatus.Verified : VerificationStatus.Unverified;
            company.SuspensionReason = null;
            _notifications.Add(company.Id, NotificationTypes.Account, "Your company account was reinstated. Welcome back to AssetX.");
            _audit.Log(AdminActions.ReinstateCompany, Target, company.Id);
            await _db.SaveChangesAsync();
            return Back(id, $"{company.Name} was reinstated.");
        }

        private async Task<IActionResult> WithReason(int id, ReasonForm form, string formName,
            Func<Company, bool> allowed, Func<Company, string, string> apply)
        {
            var company = await _db.Companies.FindAsync(id);
            if (company == null) return NotFound();
            if (!allowed(company)) return Back(id, "That action isn't available for this company right now.");

            if (!ModelState.IsValid)
            {
                var model = (await DetailsModel(id))!;
                model.OpenForm = formName;
                model.Reason = form;
                return DetailsView(model);
            }

            var message = apply(company, form.Reason.Trim());
            await _db.SaveChangesAsync();
            return Back(id, message);
        }

        private IActionResult Back(int id, string message)
        {
            TempData["Toast"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }

        private IActionResult DetailsView(AdminCompanyDetailsViewModel model)
        {
            ViewData["Side"] = AdminQueries.QueueStatuses.Contains(model.Company.Status) ? "Verification" : "Companies";
            return View(nameof(Details), model);
        }

        private async Task<AdminCompanyDetailsViewModel?> DetailsModel(int id)
        {
            var model = await _db.Companies.Where(c => c.Id == id).Select(c => new AdminCompanyDetailsViewModel
            {
                Phone = c.Phone,
                VerificationDate = c.VerificationDate,
                RejectionReason = c.RejectionReason,
                SuspensionReason = c.SuspensionReason,
                VerifiedBy = c.VerifiedByAdmin != null ? c.VerifiedByAdmin.Name : null,
                Purchases = c.Purchases.Count,
                Sales = c.Sales.Count,
                OpenDisputes = c.Purchases.Concat(c.Sales).Count(t => t.Status == TransactionStatus.Disputed)
            }).FirstOrDefaultAsync();
            if (model == null) return null;

            model.Company = await _db.Companies.Where(c => c.Id == id).ToAdminRows().FirstAsync();
            model.RecentListings = await _db.Listings.Where(l => l.SellerCompanyId == id && l.Status != ListingStatus.Draft)
                .OrderByDescending(l => l.CreatedDate).ToAdminRows().Take(5).ToListAsync();
            model.History = await _db.AdminActionLogs.Where(l => l.TargetType == Target && l.TargetId == id)
                .OrderByDescending(l => l.CreatedDate).ToAdminRows().ToListAsync();
            return model;
        }
    }
}
