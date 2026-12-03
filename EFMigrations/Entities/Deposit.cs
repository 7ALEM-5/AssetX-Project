using EFMigrations.Enums;

namespace EFMigrations.Entities
{
    public class Deposit
    {
        public int Id { get; set; }
        public DepositType DepositType { get; set; }
        public decimal Amount { get; set; }
        public DepositStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? ReleasedDate { get; set; }

        public int AuctionId { get; set; }
        public Auction Auction { get; set; } = null!;

        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
