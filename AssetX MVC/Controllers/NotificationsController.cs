using AssetX_MVC.Models;
using AssetX_MVC.Services;
using EFMigrations.Contexts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Controllers
{
    [Authorize(Roles = CurrentCompany.CompanyRole)]
    public class NotificationsController : Controller
    {
        private const int PageSize = 30;

        private readonly AssetXDbContext _db;
        private readonly CurrentCompany _current;

        public NotificationsController(AssetXDbContext db, CurrentCompany current)
        {
            _db = db;
            _current = current;
        }

        public async Task<IActionResult> Index(string? filter, int page = 1)
        {
            var id = _current.Id!.Value;
            var mine = _db.Notifications.Where(n => n.CompanyId == id);

            var byType = await mine.GroupBy(n => n.Type).Select(g => new { g.Key, Count = g.Count() }).ToListAsync();
            var match = NotificationLook.Filters.FirstOrDefault(f => f.Key == filter);
            filter = filter == "unread" || match.Key != null ? filter : "all";

            var filtered = filter == "unread" ? mine.Where(n => !n.IsRead)
                : match.Key != null ? mine.Where(n => n.Type == match.Type)
                : mine;

            page = Math.Max(1, page);
            var rows = await filtered
                .OrderByDescending(n => n.CreatedDate).ThenByDescending(n => n.Id)
                .Take(page * PageSize + 1)
                .Select(n => new NotificationRow
                {
                    Id = n.Id,
                    Type = n.Type,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    CreatedDate = n.CreatedDate
                })
                .ToListAsync();

            var today = DateTime.Today;
            var weekStart = today.AddDays(-6);
            var shown = rows.Take(page * PageSize).ToList();
            var model = new NotificationsViewModel
            {
                Filter = filter!,
                Page = page,
                HasMore = rows.Count > page * PageSize,
                Total = byType.Sum(t => t.Count),
                Unread = await mine.CountAsync(n => !n.IsRead),
                TypeCounts = byType.ToDictionary(t => t.Key, t => t.Count),
                Groups = new[]
                {
                    new NotificationGroup { Label = "Today", Items = shown.Where(n => n.CreatedDate >= today).ToList() },
                    new NotificationGroup { Label = "Earlier this week", Items = shown.Where(n => n.CreatedDate < today && n.CreatedDate >= weekStart).ToList() },
                    new NotificationGroup { Label = "Older", Items = shown.Where(n => n.CreatedDate < weekStart).ToList() }
                }.Where(g => g.Items.Count > 0).ToList()
            };

            ViewData["Side"] = "Notifications";
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Open(int id)
        {
            var companyId = _current.Id!.Value;
            var notification = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.CompanyId == companyId);
            if (notification == null) return NotFound();
            if (!notification.IsRead)
            {
                notification.IsRead = true;
                await _db.SaveChangesAsync();
            }
            return LocalRedirect(NotificationLook.Link(notification.Type).Url);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id, string? filter)
        {
            var companyId = _current.Id!.Value;
            await _db.Notifications.Where(n => n.Id == id && n.CompanyId == companyId)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
            return RedirectToAction(nameof(Index), new { filter });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead(string? filter)
        {
            var companyId = _current.Id!.Value;
            var count = await _db.Notifications.Where(n => n.CompanyId == companyId && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
            TempData["Toast"] = count == 0 ? "You're all caught up." : $"Marked {Format.Count(count, "notification", "notifications")} as read.";
            return RedirectToAction(nameof(Index), new { filter });
        }
    }
}
