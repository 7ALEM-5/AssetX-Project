using EFMigrations.Contexts;
using EFMigrations.Entities;

namespace AssetX_MVC.Services
{
    public static class NotificationTypes
    {
        public const string Account = "Account";
        public const string Listing = "Listing";
        public const string Auction = "Auction";
        public const string Rfq = "Rfq";
        public const string Transaction = "Transaction";
        public const string Dispute = "Dispute";
    }

    public class NotificationService
    {
        private readonly AssetXDbContext _db;

        public NotificationService(AssetXDbContext db)
        {
            _db = db;
        }

        public void Add(int companyId, string type, string message)
        {
            _db.Notifications.Add(new Notification
            {
                CompanyId = companyId,
                Type = type,
                Message = message.Length > 1000 ? message[..1000] : message,
                IsRead = false,
                CreatedDate = DateTime.Now
            });
        }

        public async Task CreateAsync(int companyId, string type, string message)
        {
            Add(companyId, type, message);
            await _db.SaveChangesAsync();
        }
    }
}
