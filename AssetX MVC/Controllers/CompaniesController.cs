using AssetX_MVC.Data;
using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Controllers
{
    public class CompaniesController : Controller
    {
        private readonly AssetXDbContext _db;
        private readonly CurrentCompany _current;

        public CompaniesController(AssetXDbContext db, CurrentCompany current)
        {
            _db = db;
            _current = current;
        }

        public async Task<IActionResult> Profile(int id)
        {
            var viewerId = _current.Id;
            var model = await _db.Companies
                .Where(c => c.Id == id)
                .Select(c => new CompanyProfileViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Address = c.Address,
                    Status = c.VerificationStatus,
                    MemberSince = c.CreatedDate,
                    VerifiedOn = c.VerificationDate,
                    CompletedSales = c.Sales.Count(t => t.Status == TransactionStatus.Completed),
                    ActiveAuctions = c.Listings.Count(l => l.Status == ListingStatus.Published && l.Auction != null && l.Auction.Status == AuctionStatus.Active),
                    IsMine = viewerId != null && c.Id == viewerId
                })
                .FirstOrDefaultAsync();

            if (model == null) return NotFound();
            if (model.Status == VerificationStatus.Suspended && !model.IsMine) return NotFound();

            model.Listings = await _db.Listings
                .Where(l => l.SellerCompanyId == id && l.Status == ListingStatus.Published)
                .OrderByDescending(l => l.CreatedDate)
                .ToCards()
                .ToListAsync();

            return View(model);
        }
    }
}
