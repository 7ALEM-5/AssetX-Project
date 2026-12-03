using EFMigrations.Enums;

namespace EFMigrations.Entities
{
    public class Transaction
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public decimal CommissionAmount { get; set; }
        public TransactionStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? CompletedDate { get; set; }

        public int BuyerCompanyId { get; set; }
        public Company BuyerCompany { get; set; } = null!;

        public int SellerCompanyId { get; set; }
        public Company SellerCompany { get; set; } = null!;

        public int? ListingId { get; set; }
        public Listing? Listing { get; set; }

        public int? AuctionId { get; set; }
        public Auction? Auction { get; set; }

        public int? OfferId { get; set; }
        public Offer? Offer { get; set; }

        public ICollection<Dispute> Disputes { get; set; } = new List<Dispute>();
    }
}
