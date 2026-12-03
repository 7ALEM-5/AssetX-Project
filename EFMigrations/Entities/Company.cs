using EFMigrations.Enums;

namespace EFMigrations.Entities
{
    public class Company
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Email { get; set; } = null!;
        public bool EmailVerified { get; set; }
        public string PasswordHash { get; set; } = null!;
        public string Phone { get; set; } = null!;
        public string Address { get; set; } = null!;
        public DateTime CreatedDate { get; set; }

        public string? VerificationToken { get; set; }
        public DateTime? TokenExpiry { get; set; }

        public VerificationStatus VerificationStatus { get; set; }
        public DateTime? VerificationDate { get; set; }
        public string? RejectionReason { get; set; }
        public string? SuspensionReason { get; set; }

        public int? VerifiedByAdminId { get; set; }
        public Admin? VerifiedByAdmin { get; set; }

        public ICollection<Listing> Listings { get; set; } = new List<Listing>();
        public ICollection<Rfq> Rfqs { get; set; } = new List<Rfq>();
        public ICollection<Offer> Offers { get; set; } = new List<Offer>();
        public ICollection<Bid> Bids { get; set; } = new List<Bid>();
        public ICollection<Deposit> Deposits { get; set; } = new List<Deposit>();
        public ICollection<Transaction> Purchases { get; set; } = new List<Transaction>();
        public ICollection<Transaction> Sales { get; set; } = new List<Transaction>();
        public ICollection<Dispute> FiledDisputes { get; set; } = new List<Dispute>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
