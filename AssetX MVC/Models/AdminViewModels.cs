using System.ComponentModel.DataAnnotations;
using EFMigrations.Enums;

namespace AssetX_MVC.Models
{
    public class AdminSignInForm
    {
        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";
    }

    public class AdminSignInViewModel
    {
        public AdminSignInForm Form { get; set; } = new();
        public string? ReturnUrl { get; set; }
    }

    public record ReasonAction(string Action, int Id, string Key, string Summary, string Label, string Hint, string Button,
        string Tone, bool Open, string? Error, string? Value, string? Confirm = null);

    public class ReasonForm
    {
        [Required(ErrorMessage = "Write a reason so the company knows what to fix.")]
        [StringLength(500, MinimumLength = 5, ErrorMessage = "Write the reason in 5 to 500 characters.")]
        public string Reason { get; set; } = "";
    }

    public class AdminCompanyRow
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string Address { get; set; } = "";
        public VerificationStatus Status { get; set; }
        public bool EmailVerified { get; set; }
        public DateTime CreatedDate { get; set; }
        public int Listings { get; set; }
        public int Deals { get; set; }
    }

    public class AdminListingRow
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string? ImagePath { get; set; }
        public string Condition { get; set; } = "";
        public int Quantity { get; set; }
        public SaleType SaleType { get; set; }
        public ListingStatus Status { get; set; }
        public decimal? Price { get; set; }
        public string CategoryName { get; set; } = "";
        public int SellerId { get; set; }
        public string SellerName { get; set; } = "";
        public VerificationStatus SellerStatus { get; set; }
        public DateTime CreatedDate { get; set; }

        public string Image => ImagePath ?? "/img/assets/placeholder.svg";
    }

    public class AdminAuctionRow
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string? ImagePath { get; set; }
        public string Condition { get; set; } = "";
        public int Quantity { get; set; }
        public string SellerName { get; set; } = "";
        public int Bids { get; set; }
        public decimal HighBid { get; set; }
        public DateTime EndTime { get; set; }
        public AuctionStatus Status { get; set; }

        public string Image => ImagePath ?? "/img/assets/placeholder.svg";
    }

    public class AdminRfqRow
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public int Quantity { get; set; }
        public string BuyerName { get; set; } = "";
        public int Offers { get; set; }
        public DateTime Deadline { get; set; }
        public RfqStatus Status { get; set; }
    }

    public class AdminLogRow
    {
        public string AdminName { get; set; } = "";
        public string ActionType { get; set; } = "";
        public string TargetType { get; set; } = "";
        public int TargetId { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public int PendingCompanies { get; set; }
        public int ListingsToReview { get; set; }
        public int ActiveAuctions { get; set; }
        public int OpenDisputes { get; set; }
        public List<AdminCompanyRow> CompanyQueue { get; set; } = new();
        public List<AdminListingRow> ListingQueue { get; set; } = new();
        public List<AdminAuctionRow> Auctions { get; set; } = new();
        public List<AdminRfqRow> Rfqs { get; set; } = new();
        public List<AdminLogRow> Log { get; set; } = new();
    }

    public class AdminCompaniesViewModel
    {
        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public string Side { get; set; } = "";
        public string? Status { get; set; }
        public string? Q { get; set; }
        public bool QueueOnly { get; set; }
        public Dictionary<string, int> Counts { get; set; } = new();
        public List<AdminCompanyRow> Rows { get; set; } = new();
    }

    public class AdminCompanyDetailsViewModel
    {
        public AdminCompanyRow Company { get; set; } = new();
        public string Phone { get; set; } = "";
        public DateTime? VerificationDate { get; set; }
        public string? RejectionReason { get; set; }
        public string? SuspensionReason { get; set; }
        public string? VerifiedBy { get; set; }
        public int Purchases { get; set; }
        public int Sales { get; set; }
        public int OpenDisputes { get; set; }
        public List<AdminListingRow> RecentListings { get; set; } = new();
        public List<AdminLogRow> History { get; set; } = new();
        public string? OpenForm { get; set; }
        public ReasonForm Reason { get; set; } = new();
    }

    public class AdminListingsViewModel
    {
        public string Tab { get; set; } = "pending";
        public Dictionary<string, int> Counts { get; set; } = new();
        public List<AdminListingRow> Rows { get; set; } = new();
    }

    public class AdminListingReviewViewModel
    {
        public AdminListingRow Listing { get; set; } = new();
        public string Description { get; set; } = "";
        public string Location { get; set; } = "";
        public List<string> Images { get; set; } = new();
        public string? RejectionReason { get; set; }
        public decimal? StartingPrice { get; set; }
        public decimal? BidIncrement { get; set; }
        public decimal? DepositAmount { get; set; }
        public int? AuctionDays { get; set; }
        public string? ModeratedBy { get; set; }
        public bool OpenReject { get; set; }
        public ReasonForm Reason { get; set; } = new();
    }

    public class AdminMonitoringViewModel
    {
        public string Tab { get; set; } = "auctions";
        public List<AdminAuctionRow> Auctions { get; set; } = new();
        public List<AdminRfqRow> Rfqs { get; set; } = new();
        public int LiveAuctions { get; set; }
        public int OpenRfqs { get; set; }
        public decimal HeldPayments { get; set; }
        public decimal HeldDeposits { get; set; }
    }

    public class AdminDisputeRow
    {
        public int Id { get; set; }
        public int TransactionId { get; set; }
        public DateTime TransactionDate { get; set; }
        public string Title { get; set; } = "";
        public decimal Amount { get; set; }
        public string FiledBy { get; set; } = "";
        public string BuyerName { get; set; } = "";
        public string SellerName { get; set; } = "";
        public DisputeStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }

        public string TransactionCode => $"TX-{TransactionDate:yyyy}-{TransactionId:D4}";
    }

    public class AdminDisputesViewModel
    {
        public string Tab { get; set; } = "open";
        public Dictionary<string, int> Counts { get; set; } = new();
        public List<AdminDisputeRow> Rows { get; set; } = new();
    }

    public class ResolveDisputeForm
    {
        [Required(ErrorMessage = "Choose how to settle the deal.")]
        public string? Outcome { get; set; }

        [Required(ErrorMessage = "Write the resolution both companies will see.")]
        [StringLength(1000, MinimumLength = 10, ErrorMessage = "Write the resolution in 10 to 1,000 characters.")]
        public string Resolution { get; set; } = "";
    }

    public class AdminDisputeDetailsViewModel
    {
        public AdminDisputeRow Dispute { get; set; } = new();
        public string Reason { get; set; } = "";
        public string? Resolution { get; set; }
        public DateTime? ResolvedDate { get; set; }
        public string? HandledBy { get; set; }
        public TransactionStatus TransactionStatus { get; set; }
        public string Source { get; set; } = "";
        public int BuyerId { get; set; }
        public string BuyerEmail { get; set; } = "";
        public string BuyerPhone { get; set; } = "";
        public int SellerId { get; set; }
        public string SellerEmail { get; set; } = "";
        public string SellerPhone { get; set; } = "";
        public ResolveDisputeForm Form { get; set; } = new();
    }

    public static class AdminBadges
    {
        public static StatusBadge Dispute(DisputeStatus status) => status switch
        {
            DisputeStatus.UnderReview => new("Under review", "blue"),
            DisputeStatus.Resolved => new("Resolved", "green"),
            _ => new("Open", "red")
        };

        public static StatusBadge Auction(AuctionStatus status) => status switch
        {
            AuctionStatus.Active => new("Live", "green"),
            AuctionStatus.Scheduled => new("Scheduled", "amber"),
            AuctionStatus.Ended => new("Ended", "grey"),
            _ => new("Cancelled", "grey")
        };
    }
}
