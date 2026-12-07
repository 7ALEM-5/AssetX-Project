using EFMigrations.Enums;

namespace AssetX_MVC.Models
{
    public record StatusBadge(string Text, string Tone, bool Dot = true);

    public record EmptyState(string Icon, string Title, string Text, string? ActionText = null, string? ActionUrl = null);

    public record StatCard(string Icon, string Label, string Value, string? Url = null, string Tone = "green");

    public class ListingCardViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public string Condition { get; set; } = "";
        public int Quantity { get; set; }
        public string Location { get; set; } = "";
        public SaleType SaleType { get; set; }
        public ListingStatus Status { get; set; }
        public decimal? Price { get; set; }
        public int BidCount { get; set; }
        public DateTime? AuctionEnds { get; set; }
        public int? AuctionId { get; set; }
        public string? ImagePath { get; set; }
        public int SellerId { get; set; }
        public string SellerName { get; set; } = "";
        public VerificationStatus SellerStatus { get; set; }
        public DateTime CreatedDate { get; set; }

        public bool IsAuction => SaleType == SaleType.Auction;
        public string Image => ImagePath ?? "/img/assets/placeholder.svg";
    }

    public static class Badges
    {
        public static StatusBadge Listing(ListingStatus status) => status switch
        {
            ListingStatus.Published => new("Published", "green"),
            ListingStatus.PendingReview => new("Pending review", "amber"),
            ListingStatus.Reserved => new("Reserved", "blue"),
            ListingStatus.Sold => new("Sold", "grey"),
            ListingStatus.Rejected => new("Rejected", "red"),
            ListingStatus.Withdrawn => new("Withdrawn", "grey"),
            ListingStatus.Expired => new("Expired", "grey"),
            _ => new("Draft", "grey")
        };

        public static StatusBadge Verification(VerificationStatus status) => status switch
        {
            VerificationStatus.Verified => new("Verified", "green"),
            VerificationStatus.MoreInfoRequired => new("More info required", "blue"),
            VerificationStatus.Rejected => new("Rejected", "red"),
            VerificationStatus.Suspended => new("Suspended", "red"),
            _ => new("Pending review", "amber")
        };
    }
}
