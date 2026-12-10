using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Areas.Admin.Controllers
{
    public class ListingsController : AdminController
    {
        private const string Target = "Listing";

        private readonly AssetXDbContext _db;
        private readonly AdminAudit _audit;
        private readonly NotificationService _notifications;

        public ListingsController(AssetXDbContext db, AdminAudit audit, NotificationService notifications)
        {
            _db = db;
            _audit = audit;
            _notifications = notifications;
        }

        public async Task<IActionResult> Index(string? tab)
        {
            tab = tab is "published" or "rejected" or "all" ? tab : "pending";
            var reviewed = _db.Listings.Where(l => l.Status != ListingStatus.Draft);
            var counts = await reviewed.GroupBy(l => l.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            int Count(params ListingStatus[] s) => counts.Where(c => s.Contains(c.Key)).Sum(c => c.Count);

            var filtered = tab switch
            {
                "published" => reviewed.Where(l => l.Status == ListingStatus.Published || l.Status == ListingStatus.Reserved),
                "rejected" => reviewed.Where(l => l.Status == ListingStatus.Rejected),
                "all" => reviewed,
                _ => reviewed.Where(l => l.Status == ListingStatus.PendingReview)
            };

            var model = new AdminListingsViewModel
            {
                Tab = tab,
                Counts = new Dictionary<string, int>
                {
                    ["pending"] = Count(ListingStatus.PendingReview),
                    ["published"] = Count(ListingStatus.Published, ListingStatus.Reserved),
                    ["rejected"] = Count(ListingStatus.Rejected),
                    ["all"] = counts.Sum(c => c.Count)
                },
                Rows = await (tab == "pending" ? filtered.OrderBy(l => l.CreatedDate) : filtered.OrderByDescending(l => l.CreatedDate))
                    .ToAdminRows().Take(200).ToListAsync()
            };

            ViewData["Side"] = "Listings";
            return View(model);
        }

        public async Task<IActionResult> Review(int id)
        {
            var model = await ReviewModel(id);
            if (model == null) return NotFound();
            ViewData["Side"] = "Listings";
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var listing = await _db.Listings.Include(l => l.Auction).Include(l => l.SellerCompany).FirstOrDefaultAsync(l => l.Id == id);
            if (listing == null) return NotFound();
            if (listing.Status != ListingStatus.PendingReview)
                return Back(id, "Only listings waiting for review can be approved.");
            if (listing.SellerCompany.VerificationStatus != VerificationStatus.Verified)
                return Back(id, "The seller isn't verified, so this listing can't be published.");

            listing.Status = ListingStatus.Published;
            listing.RejectionReason = null;
            listing.ModeratedByAdminId = _audit.AdminId;
            if (listing.Auction != null) AuctionService.Activate(listing.Auction, DateTime.Now);

            _notifications.Add(listing.SellerCompanyId, NotificationTypes.Listing,
                listing.Auction != null
                    ? $"Your listing \"{listing.Title}\" is approved. The auction is live until {Format.DateTime(listing.Auction.EndTime)}."
                    : $"Your listing \"{listing.Title}\" is approved and live on the marketplace.");
            _audit.Log(AdminActions.ApproveListing, Target, listing.Id);
            await _db.SaveChangesAsync();
            return Next($"\"{listing.Title}\" is published.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, [Bind(Prefix = "Reason")] ReasonForm form)
        {
            var listing = await _db.Listings.FirstOrDefaultAsync(l => l.Id == id);
            if (listing == null) return NotFound();
            if (listing.Status != ListingStatus.PendingReview)
                return Back(id, "Only listings waiting for review can be rejected.");

            if (!ModelState.IsValid)
            {
                var model = (await ReviewModel(id))!;
                model.OpenReject = true;
                model.Reason = form;
                ViewData["Side"] = "Listings";
                return View(nameof(Review), model);
            }

            var reason = form.Reason.Trim();
            listing.Status = ListingStatus.Rejected;
            listing.RejectionReason = reason;
            listing.ModeratedByAdminId = _audit.AdminId;
            _notifications.Add(listing.SellerCompanyId, NotificationTypes.Listing,
                $"Your listing \"{listing.Title}\" was rejected. Reason: {reason} You can edit it and submit it again.");
            _audit.Log(AdminActions.RejectListing, Target, listing.Id, reason);
            await _db.SaveChangesAsync();
            return Next($"\"{listing.Title}\" was rejected.");
        }

        private IActionResult Back(int id, string message)
        {
            TempData["Toast"] = message;
            return RedirectToAction(nameof(Review), new { id });
        }

        private IActionResult Next(string message)
        {
            TempData["Toast"] = message;
            return RedirectToAction(nameof(Index));
        }

        private async Task<AdminListingReviewViewModel?> ReviewModel(int id)
        {
            var model = await _db.Listings.Where(l => l.Id == id && l.Status != ListingStatus.Draft).Select(l => new AdminListingReviewViewModel
            {
                Description = l.Description,
                Location = l.Location,
                Images = l.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).ToList(),
                RejectionReason = l.RejectionReason,
                StartingPrice = l.Auction != null ? l.Auction.StartingPrice : null,
                BidIncrement = l.Auction != null ? l.Auction.BidIncrement : null,
                DepositAmount = l.Auction != null ? l.Auction.DepositAmount : null,
                AuctionDays = l.Auction != null ? (int?)EF.Functions.DateDiffDay(l.Auction.StartTime, l.Auction.EndTime) : null,
                ModeratedBy = l.ModeratedByAdmin != null ? l.ModeratedByAdmin.Name : null
            }).FirstOrDefaultAsync();
            if (model == null) return null;

            model.Listing = await _db.Listings.Where(l => l.Id == id).ToAdminRows().FirstAsync();
            if (model.Images.Count == 0) model.Images.Add("/img/assets/placeholder.svg");
            return model;
        }
    }
}
