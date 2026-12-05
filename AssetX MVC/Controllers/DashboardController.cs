using AssetX_MVC.Data;
using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Controllers
{
    [Authorize(Roles = CurrentCompany.CompanyRole)]
    public class DashboardController : Controller
    {
        private readonly AssetXDbContext _db;
        private readonly CurrentCompany _current;

        public DashboardController(AssetXDbContext db, CurrentCompany current)
        {
            _db = db;
            _current = current;
        }

        public async Task<IActionResult> Index()
        {
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");
            var id = company.Id;

            var mine = _db.Listings.Where(l => l.SellerCompanyId == id);
            var openStatuses = new[] { TransactionStatus.Pending, TransactionStatus.PaymentHeld, TransactionStatus.Disputed };

            var model = new SellerDashboardViewModel
            {
                CompanyName = company.Name,
                Status = company.VerificationStatus,
                ActiveListings = await mine.CountAsync(l => l.Status == ListingStatus.Published),
                PendingReview = await mine.CountAsync(l => l.Status == ListingStatus.PendingReview),
                ActiveAuctions = await mine.CountAsync(l => l.Status == ListingStatus.Published && l.Auction != null && l.Auction.Status == AuctionStatus.Active),
                OpenSales = await _db.Transactions.CountAsync(t => t.SellerCompanyId == id && openStatuses.Contains(t.Status)),
                OpenPurchases = await _db.Transactions.CountAsync(t => t.BuyerCompanyId == id && openStatuses.Contains(t.Status)),
                Listings = await mine.OrderByDescending(l => l.CreatedDate).ToMyRows().Take(5).ToListAsync(),
                Activity = await _db.Notifications
                    .Where(n => n.CompanyId == id)
                    .OrderByDescending(n => n.CreatedDate)
                    .Take(5)
                    .Select(n => new ActivityItem(n.Type, n.Message, n.CreatedDate))
                    .ToListAsync()
            };

            ViewData["Side"] = "Overview";
            return View(model);
        }
    }
}
