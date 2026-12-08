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

        public async Task<IActionResult> Buying()
        {
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");
            var id = company.Id;
            var now = DateTime.Now;
            var openStatuses = new[] { TransactionStatus.Pending, TransactionStatus.PaymentHeld, TransactionStatus.Disputed };

            var bids = await _db.Auctions
                .Where(a => a.Status == AuctionStatus.Active && a.EndTime > now && a.Bids.Any(b => b.BidderCompanyId == id))
                .Select(a => new
                {
                    a.Id,
                    a.Listing.Title,
                    Image = a.Listing.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault(),
                    Highest = a.Bids.Max(b => b.Amount),
                    Leading = a.Bids.OrderByDescending(b => b.Amount).ThenBy(b => b.BidTime).Select(b => b.BidderCompanyId).First() == id,
                    a.EndTime
                })
                .ToListAsync();

            var rfqs = await _db.Rfqs
                .Where(r => r.BuyerCompanyId == id && r.Status == RfqStatus.Open)
                .Select(r => new
                {
                    r.Id,
                    r.Title,
                    r.Deadline,
                    r.CreatedDate,
                    Offers = r.Offers.Count,
                    Latest = r.Offers.OrderByDescending(o => o.CreatedDate).Select(o => (decimal?)o.Price).FirstOrDefault(),
                    LatestDate = r.Offers.Max(o => (DateTime?)o.CreatedDate)
                })
                .ToListAsync();

            var purchases = await _db.Transactions
                .Where(t => t.BuyerCompanyId == id && openStatuses.Contains(t.Status))
                .Select(t => new
                {
                    t.Id,
                    Title = t.Listing != null ? t.Listing.Title : t.Auction != null ? t.Auction.Listing.Title : t.Offer != null ? t.Offer.Rfq.Title : "Transaction",
                    Image = t.Listing != null ? t.Listing.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault() : null,
                    t.Status,
                    t.Amount,
                    t.CreatedDate,
                    Seller = t.SellerCompany.Name
                })
                .ToListAsync();

            var activity = new List<BuyerActivityRow>();
            activity.AddRange(bids.Select(b => new BuyerActivityRow
            {
                Title = b.Title,
                Image = b.Image ?? "/img/assets/placeholder.svg",
                Badge = b.Leading ? new("Highest bid", "green") : new("Outbid", "amber"),
                Detail = Format.Egp(b.Highest),
                Note = "Auction ends in",
                Ends = b.EndTime,
                Url = $"/Auctions/Details/{b.Id}",
                ActionText = b.Leading ? "View auction" : "Bid again",
                SortDate = b.EndTime
            }));
            activity.AddRange(rfqs.Select(r => new BuyerActivityRow
            {
                Title = r.Title,
                Icon = "bi-file-earmark-text",
                Image = "",
                Badge = r.Offers > 0 ? new(r.Deadline <= now ? "Choose an offer" : "Offers received", "blue") : new("Waiting for offers", "grey"),
                Detail = Format.Count(r.Offers, "offer received", "offers received"),
                Note = r.Latest.HasValue ? "Latest: " + Format.Egp(r.Latest) : "Deadline " + Format.Date(r.Deadline),
                Url = $"/Rfqs/Details/{r.Id}",
                ActionText = "View request",
                SortDate = r.LatestDate ?? r.CreatedDate
            }));
            activity.AddRange(purchases.Select(p => new BuyerActivityRow
            {
                Title = p.Title,
                Image = p.Image ?? "",
                Icon = "bi-arrow-left-right",
                Badge = TransactionBadges.For(p.Status),
                Detail = Format.Egp(p.Amount),
                Note = "From " + p.Seller,
                Url = $"/Transactions/Details/{p.Id}",
                ActionText = p.Status == TransactionStatus.PaymentHeld ? "Confirm receipt" : "View deal",
                SortDate = p.CreatedDate
            }));

            var interests = await _db.Rfqs.Where(r => r.BuyerCompanyId == id).Select(r => r.CategoryId)
                .Concat(_db.Bids.Where(b => b.BidderCompanyId == id).Select(b => b.Auction.Listing.CategoryId))
                .Concat(_db.Transactions.Where(t => t.BuyerCompanyId == id && t.Listing != null).Select(t => t.Listing!.CategoryId))
                .Distinct()
                .ToListAsync();

            var available = _db.Listings.Visible().Where(l => l.SellerCompanyId != id);
            var recommended = await available
                .Where(l => interests.Contains(l.CategoryId))
                .OrderByDescending(l => l.CreatedDate)
                .ToCards().Take(3).ToListAsync();
            if (recommended.Count < 3)
            {
                var taken = recommended.Select(r => r.Id).ToList();
                recommended.AddRange(await available
                    .Where(l => !taken.Contains(l.Id))
                    .OrderByDescending(l => l.CreatedDate)
                    .ToCards().Take(3 - recommended.Count).ToListAsync());
            }

            var model = new BuyerDashboardViewModel
            {
                CompanyName = company.Name,
                Status = company.VerificationStatus,
                ActiveBids = bids.Count,
                OpenRfqs = rfqs.Count,
                OffersReceived = rfqs.Sum(r => r.Offers),
                OpenPurchases = purchases.Count,
                Activity = activity.OrderByDescending(a => a.SortDate).Take(8).ToList(),
                Recommended = recommended
            };

            ViewData["Side"] = "Overview";
            return View(model);
        }
    }
}
