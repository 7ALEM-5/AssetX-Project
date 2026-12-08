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
    public class RfqsController : Controller
    {
        private readonly AssetXDbContext _db;
        private readonly CurrentCompany _current;
        private readonly NotificationService _notifications;
        private readonly RfqService _rfqs;

        public RfqsController(AssetXDbContext db, CurrentCompany current, NotificationService notifications, RfqService rfqs)
        {
            _db = db;
            _current = current;
            _notifications = notifications;
            _rfqs = rfqs;
        }

        public async Task<IActionResult> Index(string? q, int? category)
        {
            await _rfqs.ExpireDueAsync();
            var now = DateTime.Now;
            var open = _db.Rfqs.Where(r => r.Status == RfqStatus.Open && r.Deadline > now
                && r.BuyerCompany.VerificationStatus != VerificationStatus.Suspended);

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                open = open.Where(r => r.Title.Contains(term) || r.Description.Contains(term) || r.BuyerCompany.Name.Contains(term));
            }
            if (category.HasValue) open = open.Where(r => r.CategoryId == category);

            var model = new RfqIndexViewModel
            {
                Q = q,
                Category = category,
                Rfqs = await Cards(open.OrderBy(r => r.Deadline)).ToListAsync(),
                Categories = await _db.Categories.OrderBy(c => c.Name)
                    .Select(c => new CategoryOption(c.Id, c.Name, c.Rfqs.Count(r => r.Status == RfqStatus.Open && r.Deadline > now)))
                    .ToListAsync()
            };

            ViewData["Nav"] = "Rfqs";
            return View(model);
        }

        public async Task<IActionResult> Details(int id, string? sort)
        {
            await _rfqs.ExpireDueAsync();
            var model = await DetailsModel(id, sort);
            if (model == null) return NotFound();
            return DetailsView(model);
        }

        [Authorize(Roles = CurrentCompany.CompanyRole)]
        public async Task<IActionResult> Mine(string? tab)
        {
            await _rfqs.ExpireDueAsync();
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");
            var id = company.Id;

            var model = new MyRfqsViewModel
            {
                Tab = tab == "offers" ? "offers" : "requests",
                Status = company.VerificationStatus,
                Requests = await _db.Rfqs
                    .Where(r => r.BuyerCompanyId == id)
                    .OrderBy(r => r.Status == RfqStatus.Open ? 0 : 1).ThenByDescending(r => r.CreatedDate)
                    .Select(r => new MyRfqRow
                    {
                        Id = r.Id,
                        Title = r.Title,
                        CategoryName = r.Category.Name,
                        Quantity = r.Quantity,
                        Status = r.Status,
                        Deadline = r.Deadline,
                        OfferCount = r.Offers.Count,
                        BestOffer = r.Offers.Min(o => (decimal?)o.Price),
                        TransactionId = r.Offers.Where(o => o.Transaction != null).Select(o => (int?)o.Transaction!.Id).FirstOrDefault()
                    })
                    .ToListAsync(),
                Offers = await _db.Offers
                    .Where(o => o.SellerCompanyId == id)
                    .OrderByDescending(o => o.CreatedDate)
                    .Select(o => new MyOfferRow
                    {
                        RfqId = o.RfqId,
                        RfqTitle = o.Rfq.Title,
                        BuyerName = o.Rfq.BuyerCompany.Name,
                        RfqStatus = o.Rfq.Status,
                        Deadline = o.Rfq.Deadline,
                        Price = o.Price,
                        Quantity = o.Quantity,
                        Status = o.Status,
                        CreatedDate = o.CreatedDate,
                        TransactionId = o.Transaction != null ? o.Transaction.Id : null
                    })
                    .ToListAsync()
            };

            ViewData["Side"] = "Rfqs";
            return View(model);
        }

        [Authorize(Roles = CurrentCompany.CompanyRole)]
        public async Task<IActionResult> Create()
        {
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");
            var model = await EditorModel(new RfqForm { Deadline = DateTime.Today.AddDays(14), Quantity = 1 }, company);
            return View(model);
        }

        [HttpPost]
        [Authorize(Roles = CurrentCompany.CompanyRole)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind(Prefix = "Form")] RfqForm form)
        {
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");

            if (form.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == form.CategoryId))
                ModelState.AddModelError("Form." + nameof(form.CategoryId), "Choose a category.");
            if (company.VerificationStatus != VerificationStatus.Verified)
                ModelState.AddModelError("", "Your company must be verified before you can publish requests for quotes.");

            if (!ModelState.IsValid)
                return View(await EditorModel(form, company));

            var rfq = new Rfq
            {
                Title = form.Title.Trim(),
                Description = form.Description.Trim(),
                CategoryId = form.CategoryId!.Value,
                Quantity = form.Quantity!.Value,
                Deadline = form.Deadline!.Value.Date.AddDays(1).AddMinutes(-1),
                Status = RfqStatus.Open,
                CreatedDate = DateTime.Now,
                BuyerCompanyId = company.Id
            };
            _db.Rfqs.Add(rfq);
            await _db.SaveChangesAsync();

            TempData["Toast"] = "Your request is live. Verified sellers can now send you offers.";
            return RedirectToAction(nameof(Details), new { id = rfq.Id });
        }

        [HttpPost]
        [Authorize(Roles = CurrentCompany.CompanyRole)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Offer(int id, [Bind(Prefix = "Offer")] OfferForm form)
        {
            var company = await _current.GetAsync();
            if (company == null) return RedirectToAction("SignIn", "Account");

            var rfq = await _db.Rfqs.Include(r => r.BuyerCompany).FirstOrDefaultAsync(r => r.Id == id);
            if (rfq == null) return NotFound();
            var existing = await _db.Offers.FirstOrDefaultAsync(o => o.RfqId == id && o.SellerCompanyId == company.Id);

            string? problem = rfq.BuyerCompanyId == company.Id ? "You can't send an offer on your own request."
                : company.VerificationStatus != VerificationStatus.Verified ? "Your company must be verified before you can send offers."
                : rfq.Status != RfqStatus.Open || rfq.Deadline <= DateTime.Now ? "This request isn't taking offers anymore."
                : existing != null && existing.Status != OfferStatus.Submitted ? "Your offer can't be changed anymore."
                : null;
            if (problem != null) ModelState.AddModelError("", problem);

            if (!ModelState.IsValid)
            {
                var model = await DetailsModel(id, null);
                if (model == null) return NotFound();
                model.Offer = form;
                return DetailsView(model);
            }

            if (existing == null)
            {
                _db.Offers.Add(new Offer
                {
                    RfqId = id,
                    SellerCompanyId = company.Id,
                    Price = form.Price!.Value,
                    Quantity = form.Quantity!.Value,
                    Terms = form.Terms.Trim(),
                    ValidUntil = form.ValidUntil?.Date,
                    Status = OfferStatus.Submitted,
                    CreatedDate = DateTime.Now
                });
                _notifications.Add(rfq.BuyerCompanyId, NotificationTypes.Rfq,
                    $"{company.Name} sent an offer of {Format.Egp(form.Price)} for \"{rfq.Title}\".");
                TempData["Toast"] = "Offer sent. We'll let you know when the buyer decides.";
            }
            else
            {
                existing.Price = form.Price!.Value;
                existing.Quantity = form.Quantity!.Value;
                existing.Terms = form.Terms.Trim();
                existing.ValidUntil = form.ValidUntil?.Date;
                _notifications.Add(rfq.BuyerCompanyId, NotificationTypes.Rfq,
                    $"{company.Name} updated their offer for \"{rfq.Title}\" to {Format.Egp(form.Price)}.");
                TempData["Toast"] = "Your offer was updated.";
            }
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [Authorize(Roles = CurrentCompany.CompanyRole)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Select(int id, int offerId)
        {
            var result = await _rfqs.SelectAsync(offerId, _current.Id!.Value);
            TempData["Toast"] = result.Message;
            return result.Ok
                ? RedirectToAction("Details", "Transactions", new { id = result.TransactionId })
                : RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [Authorize(Roles = CurrentCompany.CompanyRole)]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var companyId = _current.Id!.Value;
            var rfq = await _db.Rfqs.Include(r => r.Offers)
                .FirstOrDefaultAsync(r => r.Id == id && r.BuyerCompanyId == companyId);
            if (rfq == null) return NotFound();

            if (rfq.Status != RfqStatus.Open)
            {
                TempData["Toast"] = "This request is already closed.";
                return RedirectToAction(nameof(Details), new { id });
            }

            rfq.Status = RfqStatus.Cancelled;
            foreach (var offer in rfq.Offers.Where(o => o.Status == OfferStatus.Submitted))
            {
                offer.Status = OfferStatus.NotSelected;
                _notifications.Add(offer.SellerCompanyId, NotificationTypes.Rfq,
                    $"The buyer cancelled the request \"{rfq.Title}\", so your offer was closed.");
            }
            await _db.SaveChangesAsync();

            TempData["Toast"] = "Your request was cancelled.";
            return RedirectToAction(nameof(Mine));
        }

        private IActionResult DetailsView(RfqDetailsViewModel model)
        {
            if (model.SignedIn) ViewData["Side"] = model.Rfq.IsMine ? "Rfqs" : null;
            ViewData["Nav"] = "Rfqs";
            return View(nameof(Details), model);
        }

        private IQueryable<RfqCardViewModel> Cards(IQueryable<Rfq> rfqs)
        {
            var viewerId = _current.Id;
            return rfqs.Select(r => new RfqCardViewModel
            {
                Id = r.Id,
                Title = r.Title,
                Description = r.Description,
                CategoryName = r.Category.Name,
                Quantity = r.Quantity,
                Deadline = r.Deadline,
                CreatedDate = r.CreatedDate,
                Status = r.Status,
                BuyerId = r.BuyerCompanyId,
                BuyerName = r.BuyerCompany.Name,
                BuyerAddress = r.BuyerCompany.Address,
                BuyerStatus = r.BuyerCompany.VerificationStatus,
                OfferCount = r.Offers.Count,
                BestOffer = r.Offers.Min(o => (decimal?)o.Price),
                IsMine = viewerId != null && r.BuyerCompanyId == viewerId,
                IQuoted = viewerId != null && r.Offers.Any(o => o.SellerCompanyId == viewerId)
            });
        }

        private async Task<RfqDetailsViewModel?> DetailsModel(int id, string? sort)
        {
            var card = await Cards(_db.Rfqs.Where(r => r.Id == id)).FirstOrDefaultAsync();
            if (card == null) return null;
            if (!card.IsMine && card.BuyerStatus == VerificationStatus.Suspended) return null;

            var viewerId = _current.Id;
            var offers = _db.Offers.Where(o => o.RfqId == id);
            if (!card.IsMine) offers = offers.Where(o => o.SellerCompanyId == viewerId);

            var rows = await offers.Select(o => new OfferRow
            {
                Id = o.Id,
                SellerId = o.SellerCompanyId,
                SellerName = o.SellerCompany.Name,
                SellerStatus = o.SellerCompany.VerificationStatus,
                Price = o.Price,
                Quantity = o.Quantity,
                Terms = o.Terms,
                ValidUntil = o.ValidUntil,
                Status = o.Status,
                CreatedDate = o.CreatedDate,
                TransactionId = o.Transaction != null ? o.Transaction.Id : null
            }).ToListAsync();

            sort = sort is "unit" or "newest" or "quantity" ? sort : "price";
            rows = sort switch
            {
                "unit" => rows.OrderBy(r => r.UnitPrice).ToList(),
                "newest" => rows.OrderByDescending(r => r.CreatedDate).ToList(),
                "quantity" => rows.OrderByDescending(r => r.Quantity).ThenBy(r => r.Price).ToList(),
                _ => rows.OrderBy(r => r.Price).ToList()
            };
            var best = rows.Where(r => r.Status != OfferStatus.NotSelected).OrderBy(r => r.UnitPrice).FirstOrDefault();
            if (best != null && rows.Count > 1) best.IsBest = true;

            var model = new RfqDetailsViewModel
            {
                Rfq = card,
                Sort = sort,
                Offers = card.IsMine ? rows : new(),
                MyOffer = card.IsMine ? null : rows.FirstOrDefault(),
                SignedIn = _current.IsSignedIn,
                ViewerStatus = (await _current.GetAsync())?.VerificationStatus,
                SelectedTransactionId = rows.Select(r => r.TransactionId).FirstOrDefault(t => t != null)
            };
            if (model.MyOffer != null)
            {
                model.Offer = new OfferForm
                {
                    Price = model.MyOffer.Price,
                    Quantity = model.MyOffer.Quantity,
                    Terms = model.MyOffer.Terms,
                    ValidUntil = model.MyOffer.ValidUntil
                };
            }
            else
            {
                model.Offer.Quantity = card.Quantity;
                model.Offer.ValidUntil = card.Deadline.Date.AddDays(14);
            }
            return model;
        }

        private async Task<RfqEditorViewModel> EditorModel(RfqForm form, Company company) => new()
        {
            Form = form,
            CanPublish = company.VerificationStatus == VerificationStatus.Verified,
            Categories = await _db.Categories.OrderBy(c => c.Name).Select(c => new CategoryOption(c.Id, c.Name, 0)).ToListAsync()
        };
    }
}
