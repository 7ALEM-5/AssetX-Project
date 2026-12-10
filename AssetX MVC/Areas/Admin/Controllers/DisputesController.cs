using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Areas.Admin.Controllers
{
    public class DisputesController : AdminController
    {
        public const string CompleteOutcome = "complete";
        public const string RefundOutcome = "refund";
        private const string Target = "Dispute";

        private readonly AssetXDbContext _db;
        private readonly AdminAudit _audit;
        private readonly NotificationService _notifications;

        public DisputesController(AssetXDbContext db, AdminAudit audit, NotificationService notifications)
        {
            _db = db;
            _audit = audit;
            _notifications = notifications;
        }

        public async Task<IActionResult> Index(string? tab)
        {
            tab = tab is "resolved" or "all" ? tab : "open";
            var counts = await _db.Disputes.GroupBy(d => d.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();

            var filtered = tab switch
            {
                "resolved" => _db.Disputes.Where(d => d.Status == DisputeStatus.Resolved),
                "all" => _db.Disputes,
                _ => _db.Disputes.Where(d => d.Status != DisputeStatus.Resolved)
            };

            var model = new AdminDisputesViewModel
            {
                Tab = tab,
                Counts = new Dictionary<string, int>
                {
                    ["open"] = counts.Where(c => c.Key != DisputeStatus.Resolved).Sum(c => c.Count),
                    ["resolved"] = counts.Where(c => c.Key == DisputeStatus.Resolved).Sum(c => c.Count),
                    ["all"] = counts.Sum(c => c.Count)
                },
                Rows = await Rows(tab == "open" ? filtered.OrderBy(d => d.CreatedDate) : filtered.OrderByDescending(d => d.CreatedDate)).ToListAsync()
            };

            ViewData["Side"] = "Disputes";
            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var model = await DetailsModel(id);
            if (model == null) return NotFound();
            ViewData["Side"] = "Disputes";
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartReview(int id)
        {
            var dispute = await _db.Disputes.Include(d => d.Transaction).FirstOrDefaultAsync(d => d.Id == id);
            if (dispute == null) return NotFound();
            if (dispute.Status != DisputeStatus.Open) return Back(id, "This dispute is already being handled.");

            dispute.Status = DisputeStatus.UnderReview;
            dispute.HandledByAdminId = _audit.AdminId;
            var code = Code(dispute.Transaction);
            foreach (var companyId in new[] { dispute.Transaction.BuyerCompanyId, dispute.Transaction.SellerCompanyId })
                _notifications.Add(companyId, NotificationTypes.Dispute,
                    $"An AssetX admin started reviewing the problem reported on {code}. They may contact you for details.");
            _audit.Log(AdminActions.ReviewDispute, Target, dispute.Id);
            await _db.SaveChangesAsync();
            return Back(id, "You're now reviewing this dispute. Both companies were notified.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Resolve(int id, [Bind(Prefix = "Form")] ResolveDisputeForm form)
        {
            var dispute = await _db.Disputes
                .Include(d => d.Transaction).ThenInclude(t => t.Listing)
                .Include(d => d.Transaction).ThenInclude(t => t.Auction).ThenInclude(a => a!.Listing)
                .FirstOrDefaultAsync(d => d.Id == id);
            if (dispute == null) return NotFound();
            if (dispute.Status == DisputeStatus.Resolved) return Back(id, "This dispute is already resolved.");
            if (form.Outcome is not (CompleteOutcome or RefundOutcome))
                ModelState.AddModelError("Form.Outcome", "Choose how to settle the deal.");

            if (!ModelState.IsValid)
            {
                var model = (await DetailsModel(id))!;
                model.Form = form;
                ViewData["Side"] = "Disputes";
                return View(nameof(Details), model);
            }

            var now = DateTime.Now;
            var transaction = dispute.Transaction;
            var listing = transaction.Listing ?? transaction.Auction?.Listing;
            var resolution = form.Resolution.Trim();
            var complete = form.Outcome == CompleteOutcome;

            if (transaction.Status == TransactionStatus.Disputed)
            {
                if (complete)
                {
                    transaction.Status = TransactionStatus.Completed;
                    transaction.CompletedDate = now;
                    if (listing != null) listing.Status = ListingStatus.Sold;
                }
                else
                {
                    transaction.Status = TransactionStatus.Cancelled;
                    if (listing != null)
                        listing.Status = transaction.AuctionId == null && listing.SaleType == SaleType.FixedPrice
                            ? ListingStatus.Published
                            : ListingStatus.Expired;
                }

                if (transaction.AuctionId != null)
                {
                    var deposits = await _db.Deposits
                        .Where(d => d.AuctionId == transaction.AuctionId && d.CompanyId == transaction.BuyerCompanyId && d.Status == DepositStatus.Held)
                        .ToListAsync();
                    foreach (var deposit in deposits)
                    {
                        deposit.Status = DepositStatus.Released;
                        deposit.ReleasedDate = now;
                    }
                }
            }

            dispute.Status = DisputeStatus.Resolved;
            dispute.Resolution = resolution;
            dispute.ResolvedDate = now;
            dispute.HandledByAdminId = _audit.AdminId;

            var code = Code(transaction);
            _notifications.Add(transaction.BuyerCompanyId, NotificationTypes.Dispute,
                complete
                    ? $"The dispute on {code} was resolved and the deal is complete. {resolution}"
                    : $"The dispute on {code} was resolved. The deal is cancelled and your payment of {Format.Egp(transaction.Amount)} is refunded. {resolution}");
            _notifications.Add(transaction.SellerCompanyId, NotificationTypes.Dispute,
                complete
                    ? $"The dispute on {code} was resolved and {Format.Egp(transaction.Amount - transaction.CommissionAmount)} is released to you. {resolution}"
                    : $"The dispute on {code} was resolved. The deal is cancelled and the buyer is refunded. {resolution}");
            _audit.Log(AdminActions.ResolveDispute, Target, dispute.Id, (complete ? "Completed: " : "Refunded: ") + resolution);
            await _db.SaveChangesAsync();

            TempData["Toast"] = complete ? "Dispute resolved. The deal is complete." : "Dispute resolved. The deal is cancelled and the buyer refunded.";
            return RedirectToAction(nameof(Index));
        }

        private static string Code(Transaction t) => $"TX-{t.CreatedDate:yyyy}-{t.Id:D4}";

        private IActionResult Back(int id, string message)
        {
            TempData["Toast"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }

        private static IQueryable<AdminDisputeRow> Rows(IQueryable<Dispute> disputes) =>
            disputes.Select(d => new AdminDisputeRow
            {
                Id = d.Id,
                TransactionId = d.TransactionId,
                TransactionDate = d.Transaction.CreatedDate,
                Title = d.Transaction.Listing != null ? d.Transaction.Listing.Title
                    : d.Transaction.Auction != null ? d.Transaction.Auction.Listing.Title
                    : d.Transaction.Offer != null ? d.Transaction.Offer.Rfq.Title : "Transaction",
                Amount = d.Transaction.Amount,
                FiledBy = d.FiledByCompany.Name,
                BuyerName = d.Transaction.BuyerCompany.Name,
                SellerName = d.Transaction.SellerCompany.Name,
                Status = d.Status,
                CreatedDate = d.CreatedDate
            });

        private async Task<AdminDisputeDetailsViewModel?> DetailsModel(int id)
        {
            var row = await Rows(_db.Disputes.Where(d => d.Id == id)).FirstOrDefaultAsync();
            if (row == null) return null;

            var model = await _db.Disputes.Where(d => d.Id == id).Select(d => new AdminDisputeDetailsViewModel
            {
                Reason = d.Reason,
                Resolution = d.Resolution,
                ResolvedDate = d.ResolvedDate,
                HandledBy = d.HandledByAdmin != null ? d.HandledByAdmin.Name : null,
                TransactionStatus = d.Transaction.Status,
                Source = d.Transaction.AuctionId != null ? "Auction" : d.Transaction.OfferId != null ? "Request for quotes" : "Fixed price",
                BuyerId = d.Transaction.BuyerCompanyId,
                BuyerEmail = d.Transaction.BuyerCompany.Email,
                BuyerPhone = d.Transaction.BuyerCompany.Phone,
                SellerId = d.Transaction.SellerCompanyId,
                SellerEmail = d.Transaction.SellerCompany.Email,
                SellerPhone = d.Transaction.SellerCompany.Phone
            }).FirstAsync();
            model.Dispute = row;
            return model;
        }
    }
}
