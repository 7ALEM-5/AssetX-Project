using EFMigrations.Enums;

namespace EFMigrations.Entities
{
    public class Listing
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Condition { get; set; } = null!;
        public int Quantity { get; set; }
        public string Location { get; set; } = null!;
        public SaleType SaleType { get; set; }
        public decimal? Price { get; set; }
        public ListingStatus Status { get; set; }
        public string? RejectionReason { get; set; }
        public DateTime CreatedDate { get; set; }

        public byte[] RowVersion { get; set; } = null!;

        public int SellerCompanyId { get; set; }
        public Company SellerCompany { get; set; } = null!;

        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        public int? ModeratedByAdminId { get; set; }
        public Admin? ModeratedByAdmin { get; set; }

        public ICollection<ListingImage> Images { get; set; } = new List<ListingImage>();
        public Auction? Auction { get; set; }
        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}
