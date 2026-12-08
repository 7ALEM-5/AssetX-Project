using EFMigrations.Contexts;
using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Services
{
    public class RfqService
    {
        private readonly AssetXDbContext _db;
        private readonly NotificationService _notifications;

        public RfqService(AssetXDbContext db, NotificationService notifications)
        {
            _db = db;
            _notifications = notifications;
        }

        public static string Code(int id) => $"RFQ-{id:D4}";

        public async Task<int> ExpireDueAsync()
        {
            var now = DateTime.Now;
            var due = await _db.Rfqs
                .Where(r => r.Status == RfqStatus.Open && r.Deadline <= now && !r.Offers.Any())
                .ToListAsync();
            foreach (var rfq in due)
            {
                rfq.Status = RfqStatus.Expired;
                _notifications.Add(rfq.BuyerCompanyId, NotificationTypes.Rfq,
                    $"Your request \"{rfq.Title}\" reached its deadline without any offers and was closed.");
            }
            if (due.Count > 0) await _db.SaveChangesAsync();
            return due.Count;
        }

        public async Task<(bool Ok, string Message, int? TransactionId)> SelectAsync(int offerId, int buyerId)
        {
            var offer = await _db.Offers
                .Include(o => o.Rfq).ThenInclude(r => r.Offers)
                .Include(o => o.SellerCompany)
                .FirstOrDefaultAsync(o => o.Id == offerId && o.Rfq.BuyerCompanyId == buyerId);
            if (offer == null) return (false, "This offer doesn't exist.", null);

            var rfq = offer.Rfq;
            if (rfq.Status != RfqStatus.Open || offer.Status != OfferStatus.Submitted)
                return (false, "This request is closed, so offers can't be selected anymore.", null);
            if (offer.SellerCompany.VerificationStatus != VerificationStatus.Verified)
                return (false, "This seller can't take orders right now. Choose another offer.", null);

            var now = DateTime.Now;
            rfq.Status = RfqStatus.Closed;
            foreach (var other in rfq.Offers.Where(o => o.Id != offer.Id && o.Status == OfferStatus.Submitted))
            {
                other.Status = OfferStatus.NotSelected;
                _notifications.Add(other.SellerCompanyId, NotificationTypes.Rfq,
                    $"The buyer chose another offer for \"{rfq.Title}\". Thanks for quoting.");
            }
            offer.Status = OfferStatus.Selected;

            var transaction = new Transaction
            {
                OfferId = offer.Id,
                BuyerCompanyId = rfq.BuyerCompanyId,
                SellerCompanyId = offer.SellerCompanyId,
                Amount = offer.Price,
                CommissionAmount = 0m,
                Status = TransactionStatus.PaymentHeld,
                CreatedDate = now
            };
            _db.Transactions.Add(transaction);
            _notifications.Add(offer.SellerCompanyId, NotificationTypes.Rfq,
                $"Your offer of {Format.Egp(offer.Price)} for \"{rfq.Title}\" was selected. The buyer's payment is held while you arrange the handover.");

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _db.ChangeTracker.Clear();
                return (false, "This request was just closed. Refresh the page to see its latest state.", null);
            }
            return (true, $"You selected {offer.SellerCompany.Name}'s offer. The payment is held while you arrange the handover.", transaction.Id);
        }
    }
}
