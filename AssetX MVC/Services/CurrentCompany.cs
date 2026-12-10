using System.Security.Claims;
using EFMigrations.Contexts;
using EFMigrations.Entities;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Services
{
    public class CurrentCompany
    {
        public const string CompanyRole = "Company";

        private readonly IHttpContextAccessor _http;
        private readonly AssetXDbContext _db;
        private Company? _company;
        private bool _loaded;

        public CurrentCompany(IHttpContextAccessor http, AssetXDbContext db)
        {
            _http = http;
            _db = db;
        }

        public bool IsSignedIn
        {
            get
            {
                var user = _http.HttpContext?.User;
                return user?.Identity?.IsAuthenticated == true && user.IsInRole(CompanyRole);
            }
        }

        public int? Id
        {
            get
            {
                if (!IsSignedIn) return null;
                var value = _http.HttpContext!.User.FindFirstValue(ClaimTypes.NameIdentifier);
                return int.TryParse(value, out var id) ? id : null;
            }
        }

        private int? _unread;

        public async Task<int> UnreadCountAsync()
        {
            if (_unread.HasValue) return _unread.Value;
            var id = Id;
            _unread = id == null ? 0 : await _db.Notifications.CountAsync(n => n.CompanyId == id && !n.IsRead);
            return _unread.Value;
        }

        public async Task<Company?> GetAsync()
        {
            if (_loaded) return _company;
            _loaded = true;
            var id = Id;
            if (id == null) return null;
            _company = await _db.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
            return _company;
        }
    }
}
