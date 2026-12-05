using AssetX_MVC.Data;
using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Controllers
{
    public class MarketplaceController : Controller
    {
        private const int PageSize = 8;

        private readonly AssetXDbContext _db;
        private readonly CurrentCompany _current;

        public MarketplaceController(AssetXDbContext db, CurrentCompany current)
        {
            _db = db;
            _current = current;
        }

        public async Task<IActionResult> Index([FromQuery] MarketplaceQuery query)
        {
            var listings = _db.Listings.Visible();

            if (!string.IsNullOrWhiteSpace(query.Q))
            {
                var term = query.Q.Trim();
                listings = listings.Where(l => l.Title.Contains(term) || l.Description.Contains(term)
                    || l.SellerCompany.Name.Contains(term) || l.Category.Name.Contains(term));
            }
            if (query.Category.Count > 0) listings = listings.Where(l => query.Category.Contains(l.CategoryId));
            if (query.SaleType.Count > 0) listings = listings.Where(l => query.SaleType.Contains(l.SaleType));
            if (query.Condition.Count > 0) listings = listings.Where(l => query.Condition.Contains(l.Condition));
            if (query.Location.Count > 0) listings = listings.Where(l => query.Location.Contains(l.Location));

            var cards = listings.ToCards();
            if (query.MinPrice.HasValue) cards = cards.Where(c => c.Price >= query.MinPrice);
            if (query.MaxPrice.HasValue) cards = cards.Where(c => c.Price <= query.MaxPrice);

            cards = query.Sort switch
            {
                "price_asc" => cards.OrderBy(c => c.Price),
                "price_desc" => cards.OrderByDescending(c => c.Price),
                "ending" => cards.OrderBy(c => c.AuctionEnds == null).ThenBy(c => c.AuctionEnds),
                _ => cards.OrderByDescending(c => c.CreatedDate)
            };

            var total = await cards.CountAsync();
            var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
            query.Page = Math.Clamp(query.Page, 1, pageCount);

            var published = _db.Listings.Visible();
            var model = new MarketplaceViewModel
            {
                Query = query,
                Total = total,
                PageCount = pageCount,
                Results = await cards.Skip((query.Page - 1) * PageSize).Take(PageSize).ToListAsync(),
                Categories = await _db.Categories.OrderBy(c => c.Name)
                    .Select(c => new CategoryOption(c.Id, c.Name, c.Listings.Count(l => l.Status == ListingStatus.Published)))
                    .ToListAsync(),
                Conditions = await published.Select(l => l.Condition).Distinct().OrderBy(c => c).ToListAsync(),
                Locations = await published.Select(l => l.Location).Distinct().OrderBy(c => c).ToListAsync(),
                HasFilters = !string.IsNullOrWhiteSpace(query.Q) || query.Category.Count > 0 || query.SaleType.Count > 0
                    || query.Condition.Count > 0 || query.Location.Count > 0 || query.MinPrice.HasValue || query.MaxPrice.HasValue
            };

            ViewData["Nav"] = query.SaleType.Count == 1 && query.SaleType[0] == SaleType.Auction ? "Auctions" : "Marketplace";
            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var viewerId = _current.Id;
            var model = await _db.Listings
                .Where(l => l.Id == id)
                .Select(l => new ListingDetailsViewModel
                {
                    Id = l.Id,
                    Title = l.Title,
                    Description = l.Description,
                    Condition = l.Condition,
                    Quantity = l.Quantity,
                    Location = l.Location,
                    SaleType = l.SaleType,
                    Status = l.Status,
                    Price = l.Price,
                    CreatedDate = l.CreatedDate,
                    CategoryId = l.CategoryId,
                    CategoryName = l.Category.Name,
                    Images = l.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).ToList(),
                    SellerId = l.SellerCompanyId,
                    SellerName = l.SellerCompany.Name,
                    SellerAddress = l.SellerCompany.Address,
                    SellerStatus = l.SellerCompany.VerificationStatus,
                    SellerSince = l.SellerCompany.CreatedDate,
                    SellerListings = l.SellerCompany.Listings.Count(x => x.Status == ListingStatus.Published),
                    AuctionId = l.Auction != null ? l.Auction.Id : null,
                    StartingPrice = l.Auction != null ? l.Auction.StartingPrice : 0,
                    BidIncrement = l.Auction != null ? l.Auction.BidIncrement : 0,
                    DepositAmount = l.Auction != null ? l.Auction.DepositAmount : 0,
                    AuctionEnds = l.Auction != null ? l.Auction.EndTime : null,
                    AuctionStatus = l.Auction != null ? l.Auction.Status : null,
                    CurrentBid = l.Auction != null ? l.Auction.Bids.Max(b => (decimal?)b.Amount) : null,
                    BidCount = l.Auction != null ? l.Auction.Bids.Count : 0,
                    IsOwner = viewerId != null && l.SellerCompanyId == viewerId
                })
                .FirstOrDefaultAsync();

            if (model == null) return NotFound();

            var publicStatus = model.Status is ListingStatus.Published or ListingStatus.Reserved or ListingStatus.Sold;
            if (!publicStatus && !model.IsOwner) return NotFound();
            if (model.SellerStatus == VerificationStatus.Suspended && !model.IsOwner) return NotFound();

            if (model.Images.Count == 0) model.Images.Add("/img/assets/placeholder.svg");
            model.SignedIn = _current.IsSignedIn;
            model.ViewerStatus = (await _current.GetAsync())?.VerificationStatus;
            model.Similar = await _db.Listings.Visible()
                .Where(l => l.CategoryId == model.CategoryId && l.Id != model.Id)
                .OrderByDescending(l => l.CreatedDate)
                .ToCards()
                .Take(3)
                .ToListAsync();

            ViewData["Nav"] = "Marketplace";
            return View(model);
        }
    }
}
