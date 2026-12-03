using EFMigrations.Enums;

namespace EFMigrations.Entities
{
    public class Offer
    {
        public int Id { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string Terms { get; set; } = null!;
        public DateTime? ValidUntil { get; set; }
        public OfferStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }

        public int RfqId { get; set; }
        public Rfq Rfq { get; set; } = null!;

        public int SellerCompanyId { get; set; }
        public Company SellerCompany { get; set; } = null!;

        public Transaction? Transaction { get; set; }
    }
}
