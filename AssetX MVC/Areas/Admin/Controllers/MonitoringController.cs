using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Areas.Admin.Controllers
{
    public class MonitoringController : AdminController
    {
        private readonly AssetXDbContext _db;
        private readonly AuctionService _auctions;
        private readonly RfqService _rfqs;

        public MonitoringController(AssetXDbContext db, AuctionService auctions, RfqService rfqs)
        {
            _db = db;
            _auctions = auctions;
            _rfqs = rfqs;
        }

        public async Task<IActionResult> Index(string? tab)
        {
            await _auctions.RunDueAsync();
            await _rfqs.ExpireDueAsync();
            var now = DateTime.Now;
            tab = tab == "rfqs" ? "rfqs" : "auctions";

            var model = new AdminMonitoringViewModel
            {
                Tab = tab,
                LiveAuctions = await _db.Auctions.CountAsync(a => a.Status == AuctionStatus.Active && a.EndTime > now),
                OpenRfqs = await _db.Rfqs.CountAsync(r => r.Status == RfqStatus.Open),
                HeldPayments = await _db.Transactions
                    .Where(t => t.Status == TransactionStatus.PaymentHeld || t.Status == TransactionStatus.Disputed)
                    .SumAsync(t => (decimal?)t.Amount) ?? 0,
                HeldDeposits = await _db.Deposits.Where(d => d.Status == DepositStatus.Held).SumAsync(d => (decimal?)d.Amount) ?? 0
            };

            if (tab == "auctions")
            {
                model.Auctions = await _db.Auctions
                    .OrderBy(a => a.Status == AuctionStatus.Active ? 0 : a.Status == AuctionStatus.Scheduled ? 1 : 2)
                    .ThenByDescending(a => a.EndTime)
                    .ToAdminRows().Take(100).ToListAsync();
            }
            else
            {
                model.Rfqs = await _db.Rfqs
                    .OrderBy(r => r.Status == RfqStatus.Open ? 0 : 1)
                    .ThenBy(r => r.Deadline)
                    .ToAdminRows().Take(100).ToListAsync();
            }

            ViewData["Side"] = "Monitoring";
            return View(model);
        }
    }
}
