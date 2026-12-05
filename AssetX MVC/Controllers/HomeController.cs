using System.Diagnostics;
using AssetX_MVC.Data;
using AssetX_MVC.Models;
using EFMigrations.Contexts;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly AssetXDbContext _db;

        public HomeController(AssetXDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var visible = _db.Listings.Visible();
            var model = new HomeViewModel
            {
                Featured = await visible
                    .OrderByDescending(l => l.SaleType == SaleType.Auction)
                    .ThenByDescending(l => l.CreatedDate)
                    .ToCards()
                    .Take(2)
                    .ToListAsync(),
                Categories = await _db.Categories
                    .OrderBy(c => c.Name)
                    .Select(c => new CategoryOption(c.Id, c.Name, c.Listings.Count(l => l.Status == ListingStatus.Published)))
                    .ToListAsync(),
                PublishedCount = await visible.CountAsync(),
                VerifiedCompanies = await _db.Companies.CountAsync(c => c.VerificationStatus == VerificationStatus.Verified),
                ActiveAuctions = await _db.Auctions.CountAsync(a => a.Status == AuctionStatus.Active && a.EndTime > DateTime.Now)
            };
            return View(model);
        }

        public IActionResult Status(int id)
        {
            Response.StatusCode = id;
            return View(id);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
