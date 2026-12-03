using EFMigrations.Enums;

namespace EFMigrations.Entities
{
    public class Auction
    {
        public int Id { get; set; }
        public decimal StartingPrice { get; set; }
        public decimal BidIncrement { get; set; }
        public decimal DepositAmount { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public AuctionStatus Status { get; set; }

        public bool CancellationRequested { get; set; }
        public string? CancellationReason { get; set; }
        public int? CancellationReviewedByAdminId { get; set; }
        public Admin? CancellationReviewedByAdmin { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public int ListingId { get; set; }
        public Listing Listing { get; set; } = null!;

        public ICollection<Bid> Bids { get; set; } = new List<Bid>();
        public ICollection<Deposit> Deposits { get; set; } = new List<Deposit>();
        public Transaction? Transaction { get; set; }
    }
}
