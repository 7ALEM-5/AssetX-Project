using EFMigrations.Enums;

namespace AssetX_MVC.Models
{
    public record CategoryOption(int Id, string Name, int Count);

    public class HomeViewModel
    {
        public List<ListingCardViewModel> Featured { get; set; } = new();
        public List<CategoryOption> Categories { get; set; } = new();
        public int PublishedCount { get; set; }
        public int VerifiedCompanies { get; set; }
        public int ActiveAuctions { get; set; }
    }

    public class MarketplaceQuery
    {
        public string? Q { get; set; }
        public List<int> Category { get; set; } = new();
        public List<SaleType> SaleType { get; set; } = new();
        public List<string> Condition { get; set; } = new();
        public List<string> Location { get; set; } = new();
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string Sort { get; set; } = "newest";
        public int Page { get; set; } = 1;
    }

    public class MarketplaceViewModel
    {
        public MarketplaceQuery Query { get; set; } = new();
        public List<ListingCardViewModel> Results { get; set; } = new();
        public int Total { get; set; }
        public int PageCount { get; set; }
        public List<CategoryOption> Categories { get; set; } = new();
        public List<string> Conditions { get; set; } = new();
        public List<string> Locations { get; set; } = new();
        public bool HasFilters { get; set; }
    }

    public class ListingDetailsViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Condition { get; set; } = "";
        public int Quantity { get; set; }
        public string Location { get; set; } = "";
        public SaleType SaleType { get; set; }
        public ListingStatus Status { get; set; }
        public decimal? Price { get; set; }
        public DateTime CreatedDate { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = "";
        public List<string> Images { get; set; } = new();
        public int SellerId { get; set; }
        public string SellerName { get; set; } = "";
        public string SellerAddress { get; set; } = "";
        public VerificationStatus SellerStatus { get; set; }
        public DateTime SellerSince { get; set; }
        public int SellerListings { get; set; }
        public int? AuctionId { get; set; }
        public decimal StartingPrice { get; set; }
        public decimal BidIncrement { get; set; }
        public decimal DepositAmount { get; set; }
        public DateTime? AuctionEnds { get; set; }
        public AuctionStatus? AuctionStatus { get; set; }
        public decimal? CurrentBid { get; set; }
        public int BidCount { get; set; }
        public bool IsOwner { get; set; }
        public bool SignedIn { get; set; }
        public VerificationStatus? ViewerStatus { get; set; }
        public List<ListingCardViewModel> Similar { get; set; } = new();

        public bool IsAuction => SaleType == SaleType.Auction;
        public decimal? NextMinimumBid => CurrentBid.HasValue ? CurrentBid + BidIncrement : StartingPrice;
        public decimal? UnitPrice => Price.HasValue && Quantity > 0 ? Math.Round(Price.Value / Quantity) : null;
    }

    public class CompanyProfileViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Address { get; set; } = "";
        public VerificationStatus Status { get; set; }
        public DateTime MemberSince { get; set; }
        public DateTime? VerifiedOn { get; set; }
        public int CompletedSales { get; set; }
        public int ActiveAuctions { get; set; }
        public bool IsMine { get; set; }
        public List<ListingCardViewModel> Listings { get; set; } = new();
    }
}
