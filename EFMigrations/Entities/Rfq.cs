using EFMigrations.Enums;

namespace EFMigrations.Entities
{
    public class Rfq
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public int Quantity { get; set; }
        public DateTime Deadline { get; set; }
        public RfqStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }

        public int BuyerCompanyId { get; set; }
        public Company BuyerCompany { get; set; } = null!;

        public int CategoryId { get; set; }
        public Category Category { get; set; } = null!;

        public ICollection<Offer> Offers { get; set; } = new List<Offer>();
    }
}
