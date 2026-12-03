using EFMigrations.Enums;

namespace EFMigrations.Entities
{
    public class Bid
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public DateTime BidTime { get; set; }
        public BidStatus Status { get; set; }

        public int AuctionId { get; set; }
        public Auction Auction { get; set; } = null!;

        public int BidderCompanyId { get; set; }
        public Company BidderCompany { get; set; } = null!;
    }
}
