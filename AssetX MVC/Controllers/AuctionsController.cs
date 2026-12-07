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
    public class AuctionsController : Controller
    {
        private readonly AssetXDbContext _db;
        private readonly CurrentCompany _current;
        private readonly AuctionService _auctions;

        public AuctionsController(AssetXDbContext db, CurrentCompany current, AuctionService auctions)
        {
            _db = db;
            _current = current;
            _auctions = auctions;
        }

        public async Task<IActionResult> Index(string? sort)
        {
            await _auctions.RunDueAsync();
            var now = DateTime.Now;
            sort = sort is "newest" or "bids" or "price_asc" or "price_desc" ? sort : "ending";

            var live = _db.Listings.Visible()
                .Where(l => l.Auction != null && l.Auction.Status == AuctionStatus.Active && l.Auction.EndTime > now);

            var cards = live.ToCards();
            cards = sort switch
            {
                "newest" => cards.OrderByDescending(c => c.CreatedDate),
                "bids" => cards.OrderByDescending(c => c.BidCount),
                "price_asc" => cards.OrderBy(c => c.Price),
                "price_desc" => cards.OrderByDescending(c => c.Price),
                _ => cards.OrderBy(c => c.AuctionEnds)
            };

            var model = new AuctionsIndexViewModel
            {
                Sort = sort,
                Live = await cards.ToListAsync(),
                EndingToday = await live.CountAsync(l => l.Auction!.EndTime <= now.AddHours(24)),
                TotalBids = await live.SumAsync(l => l.Auction!.Bids.Count)
            };

            ViewData["Nav"] = "Auctions";
            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            await _auctions.RunDueAsync();
            var model = await DetailsModel(id);
            if (model == null) return NotFound();
            ViewData["Nav"] = "Auctions";
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = CurrentCompany.CompanyRole)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Bid(int id, [Bind(Prefix = "Bid")] BidForm form)
        {
            if (ModelState.IsValid)
            {
                var result = await _auctions.PlaceBidAsync(id, _current.Id!.Value, form.Amount!.Value, form.AcceptDeposit);
                if (result.Ok)
                {
                    TempData["Toast"] = result.Message;
                    return RedirectToAction(nameof(Details), new { id });
                }
                _db.ChangeTracker.Clear();
                ModelState.AddModelError("Bid.Amount", result.Message);
            }

            var model = await DetailsModel(id);
            if (model == null) return NotFound();
            model.Bid = form;
            ViewData["Nav"] = "Auctions";
            return View(nameof(Details), model);
        }

        [Authorize(Roles = CurrentCompany.CompanyRole)]
        public async Task<IActionResult> MyBids(string? tab)
        {
            await _auctions.RunDueAsync();
            var companyId = _current.Id!.Value;
            tab = tab is "won" or "ended" ? tab : "active";
            var now = DateTime.Now;

            var all = await _db.Auctions
                .Where(a => a.Bids.Any(b => b.BidderCompanyId == companyId))
                .Select(a => new
                {
                    a.Id,
                    a.Listing.Title,
                    ImagePath = a.Listing.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault(),
                    MyBid = a.Bids.Where(b => b.BidderCompanyId == companyId).Max(b => b.Amount),
                    Highest = a.Bids.Max(b => b.Amount),
                    TopBidder = a.Bids.OrderByDescending(b => b.Amount).ThenBy(b => b.BidTime).Select(b => b.BidderCompanyId).First(),
                    a.BidIncrement,
                    BidCount = a.Bids.Count,
                    a.EndTime,
                    a.Status,
                    TransactionId = a.Transaction != null && a.Transaction.BuyerCompanyId == companyId ? (int?)a.Transaction.Id : null
                })
                .ToListAsync();

            var rows = all.Select(a => new MyBidRow
            {
                AuctionId = a.Id,
                Title = a.Title,
                ImagePath = a.ImagePath,
                MyBid = a.MyBid,
                Highest = a.Highest,
                Increment = a.BidIncrement,
                BidCount = a.BidCount,
                EndTime = a.EndTime,
                TransactionId = a.TransactionId,
                State = a.Status == AuctionStatus.Cancelled ? MyBidState.Cancelled
                    : a.Status == AuctionStatus.Ended ? (a.TopBidder == companyId ? MyBidState.Won : MyBidState.Lost)
                    : a.TopBidder == companyId ? MyBidState.Leading : MyBidState.Outbid
            }).ToList();

            var model = new MyBidsViewModel
            {
                Tab = tab,
                ActiveCount = rows.Count(r => r.Open),
                WonCount = rows.Count(r => r.State == MyBidState.Won),
                EndedCount = rows.Count(r => r.State is MyBidState.Lost or MyBidState.Cancelled),
                Leading = rows.Count(r => r.State == MyBidState.Leading),
                Outbid = rows.Count(r => r.State == MyBidState.Outbid),
                Rows = tab switch
                {
                    "won" => rows.Where(r => r.State == MyBidState.Won).OrderByDescending(r => r.EndTime).ToList(),
                    "ended" => rows.Where(r => r.State is MyBidState.Lost or MyBidState.Cancelled).OrderByDescending(r => r.EndTime).ToList(),
                    _ => rows.Where(r => r.Open).OrderBy(r => r.EndTime).ToList()
                },
                Deposits = await _db.Deposits
                    .Where(d => d.CompanyId == companyId)
                    .OrderByDescending(d => d.CreatedDate)
                    .Select(d => new DepositRow
                    {
                        AuctionId = d.AuctionId,
                        Title = d.Auction.Listing.Title,
                        Amount = d.Amount,
                        Status = d.Status,
                        CreatedDate = d.CreatedDate,
                        ReleasedDate = d.ReleasedDate
                    })
                    .ToListAsync()
            };
            model.DepositsHeld = model.Deposits.Where(d => d.Status == DepositStatus.Held).Sum(d => d.Amount);

            ViewData["Side"] = "Auctions";
            return View(model);
        }

        private async Task<AuctionDetailsViewModel?> DetailsModel(int id)
        {
            var viewerId = _current.Id;
            var model = await _db.Auctions
                .Where(a => a.Id == id)
                .Select(a => new AuctionDetailsViewModel
                {
                    Id = a.Id,
                    ListingId = a.ListingId,
                    Title = a.Listing.Title,
                    Description = a.Listing.Description,
                    Condition = a.Listing.Condition,
                    Quantity = a.Listing.Quantity,
                    Location = a.Listing.Location,
                    CategoryId = a.Listing.CategoryId,
                    CategoryName = a.Listing.Category.Name,
                    Images = a.Listing.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).ToList(),
                    SellerId = a.Listing.SellerCompanyId,
                    SellerName = a.Listing.SellerCompany.Name,
                    SellerStatus = a.Listing.SellerCompany.VerificationStatus,
                    Status = a.Status,
                    ListingStatus = a.Listing.Status,
                    StartingPrice = a.StartingPrice,
                    BidIncrement = a.BidIncrement,
                    DepositAmount = a.DepositAmount,
                    StartTime = a.StartTime,
                    EndTime = a.EndTime,
                    IsOwner = viewerId != null && a.Listing.SellerCompanyId == viewerId,
                    MyDeposit = a.Deposits.Where(d => d.CompanyId == viewerId).Select(d => (DepositStatus?)d.Status).FirstOrDefault(),
                    TransactionId = a.Transaction != null && (a.Transaction.BuyerCompanyId == viewerId || a.Transaction.SellerCompanyId == viewerId)
                        ? a.Transaction.Id : null,
                    Bids = a.Bids
                        .OrderByDescending(b => b.Amount).ThenBy(b => b.BidTime)
                        .Select(b => new BidHistoryRow
                        {
                            BidderId = b.BidderCompanyId,
                            BidderName = b.BidderCompany.Name,
                            BidderStatus = b.BidderCompany.VerificationStatus,
                            Amount = b.Amount,
                            Time = b.BidTime,
                            IsMine = viewerId != null && b.BidderCompanyId == viewerId
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (model == null) return null;

            var visible = model.ListingStatus is ListingStatus.Published or ListingStatus.Reserved or ListingStatus.Sold or ListingStatus.Expired;
            if (!model.IsOwner && (!visible || model.SellerStatus == VerificationStatus.Suspended || model.Status == AuctionStatus.Scheduled))
                return null;

            for (var i = 0; i < model.Bids.Count; i++)
            {
                model.Bids[i].Number = model.Bids.Count - i;
                model.Bids[i].IsTop = i == 0;
            }
            if (model.Images.Count == 0) model.Images.Add("/img/assets/placeholder.svg");
            model.SignedIn = _current.IsSignedIn;
            model.ViewerStatus = (await _current.GetAsync())?.VerificationStatus;
            model.Bid.Amount ??= model.MinimumBid;
            return model;
        }
    }
}
