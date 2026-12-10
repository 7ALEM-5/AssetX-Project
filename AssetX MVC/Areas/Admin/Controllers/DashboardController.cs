using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Areas.Admin.Controllers
{
    public class DashboardController : AdminController
    {
        private readonly AssetXDbContext _db;
        private readonly AuctionService _auctions;
        private readonly RfqService _rfqs;

        public DashboardController(AssetXDbContext db, AuctionService auctions, RfqService rfqs)
        {
            _db = db;
            _auctions = auctions;
            _rfqs = rfqs;
        }

        public async Task<IActionResult> Index()
        {
            await _auctions.RunDueAsync();
            await _rfqs.ExpireDueAsync();
            var now = DateTime.Now;

            var queue = _db.Companies.Where(c => c.EmailVerified && AdminQueries.QueueStatuses.Contains(c.VerificationStatus));
            var pendingListings = _db.Listings.Where(l => l.Status == ListingStatus.PendingReview);
            var liveAuctions = _db.Auctions.Where(a => a.Status == AuctionStatus.Active && a.EndTime > now);
            var openRfqs = _db.Rfqs.Where(r => r.Status == RfqStatus.Open);

            var model = new AdminDashboardViewModel
            {
                PendingCompanies = await queue.CountAsync(),
                ListingsToReview = await pendingListings.CountAsync(),
                ActiveAuctions = await liveAuctions.CountAsync(),
                OpenDisputes = await _db.Disputes.CountAsync(d => d.Status != DisputeStatus.Resolved),
                CompanyQueue = await queue.OrderBy(c => c.CreatedDate).ToAdminRows().Take(5).ToListAsync(),
                ListingQueue = await pendingListings.OrderBy(l => l.CreatedDate).ToAdminRows().Take(5).ToListAsync(),
                Auctions = await liveAuctions.OrderBy(a => a.EndTime).ToAdminRows().Take(5).ToListAsync(),
                Rfqs = await openRfqs.OrderBy(r => r.Deadline).ToAdminRows().Take(5).ToListAsync(),
                Log = await _db.AdminActionLogs.OrderByDescending(l => l.CreatedDate).ToAdminRows().Take(6).ToListAsync()
            };

            ViewData["Side"] = "Overview";
            return View(model);
        }
    }
}
