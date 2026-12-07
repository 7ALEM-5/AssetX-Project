using EFMigrations.Contexts;
using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;

namespace AssetX_MVC.Services
{
    public record BidResult(bool Ok, string Message);

    public class AuctionService
    {
        private readonly AssetXDbContext _db;
        private readonly NotificationService _notifications;

        public AuctionService(AssetXDbContext db, NotificationService notifications)
        {
            _db = db;
            _notifications = notifications;
        }

        public static decimal MinimumBid(decimal? highest, decimal startingPrice, decimal increment) =>
            highest.HasValue ? highest.Value + increment : startingPrice;

        public async Task<BidResult> PlaceBidAsync(int auctionId, int companyId, decimal amount, bool acceptDeposit)
        {
            var now = DateTime.Now;
            var auction = await _db.Auctions
                .Include(a => a.Listing).ThenInclude(l => l.SellerCompany)
                .FirstOrDefaultAsync(a => a.Id == auctionId);
            if (auction == null) return new(false, "This auction doesn't exist.");

            var bidder = await _db.Companies.FirstAsync(c => c.Id == companyId);
            if (auction.Listing.SellerCompanyId == companyId)
                return new(false, "You can't bid on your own auction.");
            if (bidder.VerificationStatus != VerificationStatus.Verified)
                return new(false, "Your company must be verified before you can bid.");
            if (auction.Status != AuctionStatus.Active || auction.EndTime <= now || auction.Listing.Status != ListingStatus.Published)
                return new(false, "This auction isn't taking bids anymore.");
            if (auction.Listing.SellerCompany.VerificationStatus == VerificationStatus.Suspended)
                return new(false, "This auction isn't taking bids right now.");

            var leading = await _db.Bids
                .Where(b => b.AuctionId == auctionId)
                .OrderByDescending(b => b.Amount).ThenBy(b => b.BidTime)
                .FirstOrDefaultAsync();
            if (leading != null && leading.BidderCompanyId == companyId)
                return new(false, "You already have the highest bid.");

            var minimum = MinimumBid(leading?.Amount, auction.StartingPrice, auction.BidIncrement);
            if (amount < minimum)
                return new(false, $"Your bid must be at least {Format.Egp(minimum)}.");

            var hasDeposit = await _db.Deposits.AnyAsync(d => d.AuctionId == auctionId && d.CompanyId == companyId);
            if (!hasDeposit && auction.DepositAmount > 0 && !acceptDeposit)
                return new(false, $"Agree to the refundable deposit of {Format.Egp(auction.DepositAmount)} to place your first bid.");

            if (!hasDeposit)
            {
                _db.Deposits.Add(new Deposit
                {
                    AuctionId = auctionId,
                    CompanyId = companyId,
                    DepositType = DepositType.Buyer,
                    Amount = auction.DepositAmount,
                    Status = DepositStatus.Held,
                    CreatedDate = now
                });
            }

            if (leading != null)
            {
                leading.Status = BidStatus.Outbid;
                _notifications.Add(leading.BidderCompanyId, NotificationTypes.Auction,
                    $"You were outbid on \"{auction.Listing.Title}\". The highest bid is now {Format.Egp(amount)}.");
            }

            _db.Bids.Add(new Bid
            {
                AuctionId = auctionId,
                BidderCompanyId = companyId,
                Amount = amount,
                BidTime = now,
                Status = BidStatus.Active
            });
            _notifications.Add(auction.Listing.SellerCompanyId, NotificationTypes.Auction,
                $"New bid of {Format.Egp(amount)} on \"{auction.Listing.Title}\".");

            _db.Entry(auction).Property(a => a.Status).IsModified = true;
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return new(false, "Another bid came in at the same moment. Check the new price and try again.");
            }

            return new(true, hasDeposit
                ? $"Your bid of {Format.Egp(amount)} is now the highest."
                : $"Deposit held and your bid of {Format.Egp(amount)} is now the highest.");
        }

        public async Task<int> RunDueAsync()
        {
            var now = DateTime.Now;
            var changed = 0;

            var scheduled = await _db.Auctions
                .Where(a => a.Status == AuctionStatus.Scheduled && a.Listing.Status == ListingStatus.Published)
                .ToListAsync();
            foreach (var auction in scheduled)
            {
                Activate(auction, now);
                changed++;
            }
            if (scheduled.Count > 0) await _db.SaveChangesAsync();

            var dueIds = await _db.Auctions
                .Where(a => a.Status == AuctionStatus.Active && a.EndTime <= now)
                .Select(a => a.Id)
                .ToListAsync();
            foreach (var id in dueIds)
            {
                if (await CloseAsync(id)) changed++;
            }
            return changed;
        }

        public static void Activate(Auction auction, DateTime now)
        {
            var length = auction.EndTime - auction.StartTime;
            if (length <= TimeSpan.Zero) length = TimeSpan.FromDays(7);
            if (auction.StartTime < now)
            {
                auction.StartTime = now;
                auction.EndTime = now + length;
            }
            auction.Status = AuctionStatus.Active;
        }

        public async Task<bool> CloseAsync(int auctionId)
        {
            var now = DateTime.Now;
            var auction = await _db.Auctions
                .Include(a => a.Listing)
                .Include(a => a.Bids).ThenInclude(b => b.BidderCompany)
                .Include(a => a.Deposits)
                .FirstOrDefaultAsync(a => a.Id == auctionId);
            if (auction == null || auction.Status != AuctionStatus.Active || auction.EndTime > now) return false;

            var listing = auction.Listing;
            var winner = auction.Bids.OrderByDescending(b => b.Amount).ThenBy(b => b.BidTime).FirstOrDefault();
            auction.Status = AuctionStatus.Ended;

            if (winner == null)
            {
                if (listing.Status == ListingStatus.Published) listing.Status = ListingStatus.Expired;
                _notifications.Add(listing.SellerCompanyId, NotificationTypes.Auction,
                    $"Your auction for \"{listing.Title}\" ended with no bids.");
            }
            else
            {
                foreach (var bid in auction.Bids)
                    bid.Status = bid == winner ? BidStatus.Won : BidStatus.Outbid;

                listing.Status = ListingStatus.Reserved;
                var transaction = new Transaction
                {
                    AuctionId = auction.Id,
                    ListingId = listing.Id,
                    BuyerCompanyId = winner.BidderCompanyId,
                    SellerCompanyId = listing.SellerCompanyId,
                    Amount = winner.Amount,
                    CommissionAmount = 0m,
                    Status = TransactionStatus.PaymentHeld,
                    CreatedDate = now
                };
                _db.Transactions.Add(transaction);

                _notifications.Add(winner.BidderCompanyId, NotificationTypes.Auction,
                    $"You won the auction for \"{listing.Title}\" at {Format.Egp(winner.Amount)}. Your payment is held while you arrange the handover with the seller.");
                _notifications.Add(listing.SellerCompanyId, NotificationTypes.Auction,
                    $"Your auction for \"{listing.Title}\" ended. {winner.BidderCompany.Name} won at {Format.Egp(winner.Amount)}.");
            }

            foreach (var deposit in auction.Deposits.Where(d => d.Status == DepositStatus.Held))
            {
                if (winner != null && deposit.CompanyId == winner.BidderCompanyId) continue;
                deposit.Status = DepositStatus.Released;
                deposit.ReleasedDate = now;
                _notifications.Add(deposit.CompanyId, NotificationTypes.Auction,
                    $"The auction for \"{listing.Title}\" ended. Your deposit of {Format.Egp(deposit.Amount)} was returned.");
            }

            try
            {
                await _db.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException)
            {
                _db.ChangeTracker.Clear();
                return false;
            }
        }
    }
}
