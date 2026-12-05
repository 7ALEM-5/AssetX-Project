using AssetX_MVC.Data;
using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Controllers
{
    [Authorize(Roles = CurrentCompany.CompanyRole)]
    public class ListingsController : Controller
    {
        private static readonly string[] DraftKeys = { nameof(ListingForm.Title), nameof(ListingForm.CategoryId), nameof(ListingForm.Photos) };
        private static readonly string[] PricingKeys =
        {
            nameof(ListingForm.SaleType), nameof(ListingForm.Price), nameof(ListingForm.StartingPrice),
            nameof(ListingForm.BidIncrement), nameof(ListingForm.DepositAmount), nameof(ListingForm.AuctionDays)
        };

        private readonly AssetXDbContext _db;
        private readonly CurrentCompany _current;
        private readonly NotificationService _notifications;
        private readonly PhotoStorage _photos;

        public ListingsController(AssetXDbContext db, CurrentCompany current, NotificationService notifications, PhotoStorage photos)
        {
            _db = db;
            _current = current;
            _notifications = notifications;
            _photos = photos;
        }

        public async Task<IActionResult> Index(string? tab)
        {
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");

            var mine = _db.Listings.Where(l => l.SellerCompanyId == company.Id);
            var counts = await mine.GroupBy(l => l.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            int Count(params ListingStatus[] s) => counts.Where(c => s.Contains(c.Key)).Sum(c => c.Count);

            tab = tab is "draft" or "pending" or "published" or "rejected" or "closed" ? tab : "all";
            var filtered = tab switch
            {
                "draft" => mine.Where(l => l.Status == ListingStatus.Draft),
                "pending" => mine.Where(l => l.Status == ListingStatus.PendingReview),
                "published" => mine.Where(l => l.Status == ListingStatus.Published || l.Status == ListingStatus.Reserved),
                "rejected" => mine.Where(l => l.Status == ListingStatus.Rejected),
                "closed" => mine.Where(l => l.Status == ListingStatus.Sold || l.Status == ListingStatus.Withdrawn || l.Status == ListingStatus.Expired),
                _ => mine
            };

            var model = new MyListingsViewModel
            {
                Tab = tab,
                CanSubmit = company.VerificationStatus == VerificationStatus.Verified,
                Counts = new Dictionary<string, int>
                {
                    ["all"] = counts.Sum(c => c.Count),
                    ["draft"] = Count(ListingStatus.Draft),
                    ["pending"] = Count(ListingStatus.PendingReview),
                    ["published"] = Count(ListingStatus.Published, ListingStatus.Reserved),
                    ["rejected"] = Count(ListingStatus.Rejected),
                    ["closed"] = Count(ListingStatus.Sold, ListingStatus.Withdrawn, ListingStatus.Expired)
                },
                Listings = await filtered.OrderByDescending(l => l.CreatedDate).ToMyRows().ToListAsync()
            };

            ViewData["Side"] = "Listings";
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");
            return View("Editor", await EditorModel(new ListingForm(), company, null));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(90 * 1024 * 1024)]
        public async Task<IActionResult> Create([Bind(Prefix = "Form")] ListingForm form)
        {
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");
            form.Id = null;

            var listing = new Listing { SellerCompanyId = company.Id, CreatedDate = DateTime.Now, Status = ListingStatus.Draft };
            return await Save(form, listing, company);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");

            var listing = await _db.Listings.Include(l => l.Auction).Include(l => l.Images)
                .FirstOrDefaultAsync(l => l.Id == id && l.SellerCompanyId == company.Id);
            if (listing == null) return NotFound();
            if (!IsEditable(listing.Status))
            {
                TempData["Toast"] = "Only drafts, rejected and withdrawn listings can be edited.";
                return RedirectToAction(nameof(Index));
            }

            var form = new ListingForm
            {
                Id = listing.Id,
                Title = listing.Title,
                CategoryId = listing.CategoryId,
                Description = listing.Description,
                Condition = string.IsNullOrEmpty(listing.Condition) ? "Used - Good" : listing.Condition,
                Quantity = Math.Max(1, listing.Quantity),
                Location = listing.Location,
                SaleType = listing.SaleType,
                Price = listing.Price,
                StartingPrice = listing.Auction?.StartingPrice,
                BidIncrement = listing.Auction?.BidIncrement,
                DepositAmount = listing.Auction?.DepositAmount,
                AuctionDays = listing.Auction != null ? Math.Clamp((int)Math.Round((listing.Auction.EndTime - listing.Auction.StartTime).TotalDays), 1, 30) : 7
            };
            return View("Editor", await EditorModel(form, company, listing));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(90 * 1024 * 1024)]
        public async Task<IActionResult> Edit(int id, [Bind(Prefix = "Form")] ListingForm form)
        {
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");

            var listing = await _db.Listings.Include(l => l.Auction).Include(l => l.Images)
                .FirstOrDefaultAsync(l => l.Id == id && l.SellerCompanyId == company.Id);
            if (listing == null) return NotFound();
            if (!IsEditable(listing.Status)) return RedirectToAction(nameof(Index));

            form.Id = id;
            return await Save(form, listing, company);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Withdraw(int id)
        {
            var companyId = _current.Id;
            var listing = await _db.Listings.Include(l => l.Auction).ThenInclude(a => a!.Bids)
                .FirstOrDefaultAsync(l => l.Id == id && l.SellerCompanyId == companyId);
            if (listing == null) return NotFound();

            var hasBids = listing.Auction?.Bids.Count > 0;
            if (listing.Status is not (ListingStatus.Published or ListingStatus.PendingReview) || hasBids)
            {
                TempData["Toast"] = hasBids
                    ? "This auction already has bids, so it can't be withdrawn."
                    : "This listing can't be withdrawn in its current state.";
                return RedirectToAction(nameof(Index));
            }

            listing.Status = ListingStatus.Withdrawn;
            if (listing.Auction != null) listing.Auction.Status = AuctionStatus.Cancelled;
            await _db.SaveChangesAsync();

            TempData["Toast"] = $"\"{listing.Title}\" was withdrawn. You can edit it and submit it again.";
            return RedirectToAction(nameof(Index), new { tab = "closed" });
        }

        private async Task<IActionResult> Save(ListingForm form, Listing listing, Company company)
        {
            var submitting = form.Action == "submit";

            if (!submitting)
            {
                foreach (var key in ModelState.Keys.Where(k => !DraftKeys.Contains(Field(k))).ToList())
                    ModelState.Remove(key);
            }

            if (form.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == form.CategoryId))
                ModelState.AddModelError("Form." + nameof(form.CategoryId), "Choose a category.");

            foreach (var file in form.Photos)
            {
                var problem = PhotoStorage.Check(file);
                if (problem != null) ModelState.AddModelError("Form." + nameof(form.Photos), problem);
            }

            var keptPhotos = listing.Images.Where(i => !form.RemovePhotoIds.Contains(i.Id)).ToList();
            var photoCount = keptPhotos.Count + form.Photos.Count;
            if (photoCount > PhotoStorage.MaxPhotos)
                ModelState.AddModelError("Form." + nameof(form.Photos), $"You can add up to {PhotoStorage.MaxPhotos} photos.");
            if (submitting && photoCount == 0)
                ModelState.AddModelError("Form." + nameof(form.Photos), "Add at least one photo so buyers can see the asset.");
            if (submitting && company.VerificationStatus != VerificationStatus.Verified)
                ModelState.AddModelError("", "Your company must be verified before you can submit listings. Save it as a draft for now.");

            if (!ModelState.IsValid)
                return View("Editor", await EditorModel(form, company, listing.Id == 0 ? null : listing));

            listing.Title = form.Title.Trim();
            listing.CategoryId = form.CategoryId!.Value;
            listing.Description = form.Description?.Trim() ?? "";
            listing.Condition = form.Condition ?? "";
            listing.Quantity = form.Quantity;
            listing.Location = form.Location?.Trim() ?? "";
            listing.SaleType = form.SaleType;
            listing.Price = form.SaleType == SaleType.FixedPrice ? form.Price : null;
            listing.Status = submitting ? ListingStatus.PendingReview : ListingStatus.Draft;
            if (submitting) listing.RejectionReason = null;

            if (form.SaleType == SaleType.Auction && form.StartingPrice.HasValue && form.BidIncrement.HasValue)
            {
                var start = DateTime.Now;
                listing.Auction ??= new Auction { Status = AuctionStatus.Scheduled };
                listing.Auction.StartingPrice = form.StartingPrice.Value;
                listing.Auction.BidIncrement = form.BidIncrement.Value;
                listing.Auction.DepositAmount = form.DepositAmount ?? 0;
                listing.Auction.StartTime = start;
                listing.Auction.EndTime = start.AddDays(form.AuctionDays);
                listing.Auction.Status = AuctionStatus.Scheduled;
            }
            else if (listing.Auction != null)
            {
                _db.Auctions.Remove(listing.Auction);
                listing.Auction = null;
            }

            foreach (var removed in listing.Images.Where(i => form.RemovePhotoIds.Contains(i.Id)).ToList())
            {
                _photos.Delete(removed.ImagePath);
                listing.Images.Remove(removed);
                _db.ListingImages.Remove(removed);
            }
            foreach (var file in form.Photos)
                listing.Images.Add(new ListingImage { ImagePath = await _photos.SaveAsync(file) });

            if (listing.Id == 0) _db.Listings.Add(listing);
            await _db.SaveChangesAsync();

            if (submitting)
            {
                await _notifications.CreateAsync(company.Id, NotificationTypes.Listing,
                    $"\"{listing.Title}\" was submitted for review. We'll let you know when an admin approves it.");
                TempData["Toast"] = "Submitted for review. An admin will check it before it goes live.";
                return RedirectToAction(nameof(Index), new { tab = "pending" });
            }

            TempData["Toast"] = "Draft saved.";
            return RedirectToAction(nameof(Edit), new { id = listing.Id });
        }

        private async Task<ListingEditorViewModel> EditorModel(ListingForm form, Company company, Listing? listing)
        {
            var errorKeys = ModelState.Where(e => e.Value?.Errors.Count > 0).Select(e => e.Key).ToList();
            var step = errorKeys.Count == 0 ? 1
                : errorKeys.Any(k => !PricingKeys.Contains(Field(k)) && k != "") ? 1
                : errorKeys.Any(k => PricingKeys.Contains(Field(k))) ? 2 : 3;

            ViewData["Side"] = "Listings";
            return new ListingEditorViewModel
            {
                Form = form,
                Step = step,
                CanSubmit = company.VerificationStatus == VerificationStatus.Verified,
                RejectionReason = listing?.Status == ListingStatus.Rejected ? listing.RejectionReason : null,
                Photos = listing?.Images.Where(i => !form.RemovePhotoIds.Contains(i.Id)).OrderBy(i => i.Id)
                    .Select(i => new ExistingPhoto(i.Id, i.ImagePath)).ToList() ?? new(),
                Categories = await _db.Categories.OrderBy(c => c.Name).Select(c => new CategoryOption(c.Id, c.Name, 0)).ToListAsync()
            };
        }

        private static string Field(string key) => key.StartsWith("Form.", StringComparison.OrdinalIgnoreCase) ? key[5..] : key;

        private static bool IsEditable(ListingStatus status) =>
            status is ListingStatus.Draft or ListingStatus.Rejected or ListingStatus.Withdrawn;
    }
}
