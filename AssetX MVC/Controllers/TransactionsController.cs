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
    public class TransactionsController : Controller
    {
        private const decimal CommissionRate = 0m;

        private readonly AssetXDbContext _db;
        private readonly CurrentCompany _current;
        private readonly NotificationService _notifications;

        public TransactionsController(AssetXDbContext db, CurrentCompany current, NotificationService notifications)
        {
            _db = db;
            _current = current;
            _notifications = notifications;
        }

        public async Task<IActionResult> Index(string? tab)
        {
            var id = _current.Id!.Value;
            tab = tab is "buying" or "selling" ? tab : "all";

            var mine = _db.Transactions.Where(t => t.BuyerCompanyId == id || t.SellerCompanyId == id);
            var model = new TransactionsIndexViewModel
            {
                Tab = tab,
                BuyingCount = await mine.CountAsync(t => t.BuyerCompanyId == id),
                SellingCount = await mine.CountAsync(t => t.SellerCompanyId == id)
            };

            var filtered = tab switch
            {
                "buying" => mine.Where(t => t.BuyerCompanyId == id),
                "selling" => mine.Where(t => t.SellerCompanyId == id),
                _ => mine
            };

            model.Rows = await filtered
                .OrderByDescending(t => t.CreatedDate)
                .Select(t => new TransactionRow
                {
                    Id = t.Id,
                    Title = t.Listing != null ? t.Listing.Title
                        : t.Auction != null ? t.Auction.Listing.Title
                        : t.Offer != null ? t.Offer.Rfq.Title : "Transaction",
                    ImagePath = t.Listing != null ? t.Listing.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault()
                        : t.Auction != null ? t.Auction.Listing.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault()
                        : null,
                    Amount = t.Amount,
                    Status = t.Status,
                    CreatedDate = t.CreatedDate,
                    IAmBuyer = t.BuyerCompanyId == id,
                    CounterpartyName = t.BuyerCompanyId == id ? t.SellerCompany.Name : t.BuyerCompany.Name,
                    Source = t.AuctionId != null ? "Auction" : t.OfferId != null ? "Request for quotes" : "Fixed price"
                })
                .ToListAsync();

            ViewData["Side"] = "Transactions";
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Buy(int id)
        {
            var model = await BuyModel(id);
            if (model == null) return NotFound();
            ViewData["Nav"] = "Marketplace";
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Buy")]
        public async Task<IActionResult> BuyPost(int id)
        {
            var model = await BuyModel(id);
            if (model == null) return NotFound();
            if (!model.CanBuy)
            {
                ViewData["Nav"] = "Marketplace";
                return View("Buy", model);
            }

            var buyer = (await _current.GetAsync())!;
            var listing = await _db.Listings.FirstAsync(l => l.Id == id);
            listing.Status = ListingStatus.Reserved;

            var price = listing.Price!.Value;
            var transaction = new Transaction
            {
                ListingId = listing.Id,
                BuyerCompanyId = buyer.Id,
                SellerCompanyId = listing.SellerCompanyId,
                Amount = price,
                CommissionAmount = Math.Round(price * CommissionRate, 2),
                Status = TransactionStatus.PaymentHeld,
                CreatedDate = DateTime.Now
            };
            _db.Transactions.Add(transaction);

            _notifications.Add(listing.SellerCompanyId, NotificationTypes.Transaction,
                $"{buyer.Name} bought \"{listing.Title}\" for {Format.Egp(price)}. The payment is held until they confirm receipt. Arrange the handover with them.");
            _notifications.Add(buyer.Id, NotificationTypes.Transaction,
                $"You bought \"{listing.Title}\". Your payment is held until you confirm you received the asset.");

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _db.ChangeTracker.Clear();
                model = (await BuyModel(id))!;
                model.CanBuy = false;
                model.Problem = "Another company bought this asset a moment ago.";
                ViewData["Nav"] = "Marketplace";
                return View("Buy", model);
            }

            TempData["Toast"] = "Purchase confirmed. Your payment is held while you arrange the handover.";
            return RedirectToAction(nameof(Details), new { id = transaction.Id });
        }

        public async Task<IActionResult> Details(int id)
        {
            var model = await DetailsModel(id);
            if (model == null) return NotFound();
            ViewData["Side"] = "Transactions";
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReceipt(int id)
        {
            var companyId = _current.Id;
            var transaction = await _db.Transactions
                .Include(t => t.Listing)
                .Include(t => t.Auction).ThenInclude(a => a!.Listing)
                .Include(t => t.BuyerCompany)
                .FirstOrDefaultAsync(t => t.Id == id && t.BuyerCompanyId == companyId);
            if (transaction == null) return NotFound();

            if (transaction.Status != TransactionStatus.PaymentHeld)
            {
                TempData["Toast"] = "This transaction can't be confirmed in its current state.";
                return RedirectToAction(nameof(Details), new { id });
            }

            transaction.Status = TransactionStatus.Completed;
            transaction.CompletedDate = DateTime.Now;
            var listing = transaction.Listing ?? transaction.Auction?.Listing;
            if (listing != null) listing.Status = ListingStatus.Sold;
            if (transaction.AuctionId != null)
            {
                var deposits = await _db.Deposits
                    .Where(d => d.AuctionId == transaction.AuctionId && d.CompanyId == transaction.BuyerCompanyId && d.Status == DepositStatus.Held)
                    .ToListAsync();
                foreach (var deposit in deposits)
                {
                    deposit.Status = DepositStatus.Released;
                    deposit.ReleasedDate = DateTime.Now;
                }
            }

            _notifications.Add(transaction.SellerCompanyId, NotificationTypes.Transaction,
                $"{transaction.BuyerCompany.Name} confirmed receipt{(listing != null ? $" of \"{listing.Title}\"" : "")}. The deal is complete and {Format.Egp(transaction.Amount - transaction.CommissionAmount)} is released to you.");
            await _db.SaveChangesAsync();

            TempData["Toast"] = "Receipt confirmed. The deal is complete.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReportProblem(int id, [Bind(Prefix = "Dispute")] DisputeForm form)
        {
            var companyId = _current.Id!.Value;
            var transaction = await _db.Transactions
                .Include(t => t.BuyerCompany).Include(t => t.SellerCompany)
                .FirstOrDefaultAsync(t => t.Id == id && (t.BuyerCompanyId == companyId || t.SellerCompanyId == companyId));
            if (transaction == null) return NotFound();

            if (transaction.Status != TransactionStatus.PaymentHeld)
            {
                TempData["Toast"] = "You can only report a problem while the payment is held.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (!ModelState.IsValid)
            {
                var model = (await DetailsModel(id))!;
                ViewData["Side"] = "Transactions";
                ViewData["OpenDispute"] = true;
                return View("Details", model);
            }

            transaction.Status = TransactionStatus.Disputed;
            _db.Disputes.Add(new Dispute
            {
                TransactionId = transaction.Id,
                FiledByCompanyId = companyId,
                Reason = form.Reason.Trim(),
                Status = DisputeStatus.Open,
                CreatedDate = DateTime.Now
            });

            var filer = transaction.BuyerCompanyId == companyId ? transaction.BuyerCompany : transaction.SellerCompany;
            var other = transaction.BuyerCompanyId == companyId ? transaction.SellerCompanyId : transaction.BuyerCompanyId;
            _notifications.Add(other, NotificationTypes.Dispute,
                $"{filer.Name} reported a problem with transaction TX-{transaction.CreatedDate:yyyy}-{transaction.Id:D4}. An AssetX admin will review it and contact both companies.");
            _notifications.Add(companyId, NotificationTypes.Dispute,
                $"We received your report on transaction TX-{transaction.CreatedDate:yyyy}-{transaction.Id:D4}. The payment stays held while an admin reviews it.");
            await _db.SaveChangesAsync();

            TempData["Toast"] = "Problem reported. The payment stays held while an admin reviews it.";
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<BuyViewModel?> BuyModel(int id)
        {
            var card = await _db.Listings.Where(l => l.Id == id).ToCards().FirstOrDefaultAsync();
            if (card == null || card.SaleType != SaleType.FixedPrice) return null;

            var model = new BuyViewModel
            {
                Listing = card,
                SellerAddress = await _db.Companies.Where(c => c.Id == card.SellerId).Select(c => c.Address).FirstAsync()
            };

            var buyer = await _current.GetAsync();
            if (buyer == null) return null;

            model.Problem = card.SellerId == buyer.Id ? "This is your own listing."
                : card.Status != ListingStatus.Published ? "This asset is no longer available."
                : buyer.VerificationStatus != VerificationStatus.Verified ? "Your company must be verified before you can buy."
                : card.SellerStatus != VerificationStatus.Verified ? "This seller can't take orders right now."
                : null;
            model.CanBuy = model.Problem == null;
            return model;
        }

        private async Task<TransactionDetailsViewModel?> DetailsModel(int id)
        {
            var companyId = _current.Id!.Value;
            var model = await _db.Transactions
                .Where(t => t.Id == id && (t.BuyerCompanyId == companyId || t.SellerCompanyId == companyId))
                .Select(t => new TransactionDetailsViewModel
                {
                    Id = t.Id,
                    Status = t.Status,
                    Amount = t.Amount,
                    Commission = t.CommissionAmount,
                    CreatedDate = t.CreatedDate,
                    CompletedDate = t.CompletedDate,
                    ListingId = t.ListingId ?? (t.Auction != null ? t.Auction.ListingId : null),
                    Title = t.Listing != null ? t.Listing.Title
                        : t.Auction != null ? t.Auction.Listing.Title
                        : t.Offer != null ? t.Offer.Rfq.Title : "Transaction",
                    Condition = t.Listing != null ? t.Listing.Condition
                        : t.Auction != null ? t.Auction.Listing.Condition : "",
                    Quantity = t.Listing != null ? t.Listing.Quantity
                        : t.Auction != null ? t.Auction.Listing.Quantity
                        : t.Offer != null ? t.Offer.Quantity : 0,
                    ImagePath = t.Listing != null ? t.Listing.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault()
                        : t.Auction != null ? t.Auction.Listing.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault()
                        : null,
                    Source = t.AuctionId != null ? "Auction" : t.OfferId != null ? "Request for quotes" : "Fixed price",
                    BuyerId = t.BuyerCompanyId,
                    BuyerName = t.BuyerCompany.Name,
                    BuyerAddress = t.BuyerCompany.Address,
                    BuyerEmail = t.BuyerCompany.Email,
                    BuyerPhone = t.BuyerCompany.Phone,
                    SellerId = t.SellerCompanyId,
                    SellerName = t.SellerCompany.Name,
                    SellerAddress = t.SellerCompany.Address,
                    SellerEmail = t.SellerCompany.Email,
                    SellerPhone = t.SellerCompany.Phone,
                    IAmBuyer = t.BuyerCompanyId == companyId,
                    Disputes = t.Disputes.OrderBy(d => d.CreatedDate).Select(d => new DisputeInfo
                    {
                        Reason = d.Reason,
                        Status = d.Status,
                        Resolution = d.Resolution,
                        CreatedDate = d.CreatedDate,
                        FiledBy = d.FiledByCompany.Name
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (model == null) return null;

            var paid = model.Status != TransactionStatus.Pending && model.Status != TransactionStatus.Cancelled;
            model.Timeline.Add(new("Transaction created", model.Source switch
            {
                "Auction" => $"{model.BuyerName} won the auction.",
                "Request for quotes" => $"{model.BuyerName} selected {model.SellerName}'s offer.",
                _ => $"{model.BuyerName} started the purchase."
            }, model.CreatedDate, true));
            model.Timeline.Add(new("Payment held", "The payment is held by AssetX (simulated).", paid ? model.CreatedDate : null, paid));
            model.Timeline.Add(new("Seller notified", $"{model.SellerName} was asked to prepare the handover.", paid ? model.CreatedDate : null, paid));
            foreach (var d in model.Disputes)
            {
                model.Timeline.Add(new("Problem reported", $"{d.FiledBy} reported a problem. An admin is reviewing it.", d.CreatedDate, true));
                if (d.Status == DisputeStatus.Resolved)
                    model.Timeline.Add(new("Dispute resolved", d.Resolution ?? "The admin resolved the dispute.", null, true));
            }
            var completed = model.Status == TransactionStatus.Completed;
            model.Timeline.Add(new(completed ? "Receipt confirmed" : "Receipt pending",
                completed ? $"{model.BuyerName} confirmed they received the asset." : "Waiting for the buyer to confirm receipt.",
                model.CompletedDate, completed));
            return model;
        }
    }
}
