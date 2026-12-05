using System.ComponentModel.DataAnnotations;
using EFMigrations.Enums;

namespace AssetX_MVC.Models
{
    public class MyListingRow
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public string Condition { get; set; } = "";
        public int Quantity { get; set; }
        public SaleType SaleType { get; set; }
        public ListingStatus Status { get; set; }
        public decimal? Price { get; set; }
        public int BidCount { get; set; }
        public string? RejectionReason { get; set; }
        public string? ImagePath { get; set; }
        public DateTime CreatedDate { get; set; }
        public int? OpenTransactionId { get; set; }

        public string Image => ImagePath ?? "/img/assets/placeholder.svg";
        public bool CanEdit => Status is ListingStatus.Draft or ListingStatus.Rejected or ListingStatus.Withdrawn;
        public bool CanSubmit => CanEdit;
        public bool CanWithdraw => (Status == ListingStatus.Published && BidCount == 0) || Status == ListingStatus.PendingReview;
    }

    public record ActivityItem(string Type, string Message, DateTime Date);

    public class SellerDashboardViewModel
    {
        public string CompanyName { get; set; } = "";
        public VerificationStatus Status { get; set; }
        public int ActiveListings { get; set; }
        public int PendingReview { get; set; }
        public int ActiveAuctions { get; set; }
        public int OpenSales { get; set; }
        public int OpenPurchases { get; set; }
        public List<MyListingRow> Listings { get; set; } = new();
        public List<ActivityItem> Activity { get; set; } = new();
    }

    public class MyListingsViewModel
    {
        public string Tab { get; set; } = "all";
        public Dictionary<string, int> Counts { get; set; } = new();
        public List<MyListingRow> Listings { get; set; } = new();
        public bool CanSubmit { get; set; }
    }

    public class ListingForm : IValidatableObject
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Enter a title.")]
        [StringLength(200, MinimumLength = 4, ErrorMessage = "Use between 4 and 200 characters.")]
        [Display(Name = "Listing title")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Choose a category.")]
        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Describe the asset.")]
        [StringLength(4000, MinimumLength = 20, ErrorMessage = "Write at least 20 characters so buyers know what they get.")]
        public string Description { get; set; } = "";

        [Required(ErrorMessage = "Choose a condition.")]
        public string Condition { get; set; } = "Used - Good";

        [Range(1, 100000, ErrorMessage = "Quantity must be at least 1.")]
        public int Quantity { get; set; } = 1;

        [Required(ErrorMessage = "Enter where the asset is.")]
        [StringLength(200)]
        public string Location { get; set; } = "Cairo, Egypt";

        public SaleType SaleType { get; set; } = SaleType.FixedPrice;

        [Range(1, 1000000000, ErrorMessage = "Enter a price above zero.")]
        [Display(Name = "Price")]
        public decimal? Price { get; set; }

        [Range(1, 1000000000, ErrorMessage = "Enter a starting bid above zero.")]
        [Display(Name = "Starting bid")]
        public decimal? StartingPrice { get; set; }

        [Range(1, 100000000, ErrorMessage = "Enter a bid increment above zero.")]
        [Display(Name = "Bid increment")]
        public decimal? BidIncrement { get; set; }

        [Range(0, 100000000, ErrorMessage = "The deposit can't be negative.")]
        [Display(Name = "Buyer deposit")]
        public decimal? DepositAmount { get; set; }

        [Range(1, 30, ErrorMessage = "Auctions run between 1 and 30 days.")]
        [Display(Name = "Auction length")]
        public int AuctionDays { get; set; } = 7;

        public List<IFormFile> Photos { get; set; } = new();
        public List<int> RemovePhotoIds { get; set; } = new();
        public string Action { get; set; } = "draft";

        public IEnumerable<ValidationResult> Validate(ValidationContext context)
        {
            if (Action != "submit") yield break;
            if (SaleType == SaleType.FixedPrice && Price == null)
                yield return new ValidationResult("Enter a price.", new[] { nameof(Price) });
            if (SaleType == SaleType.Auction)
            {
                if (StartingPrice == null) yield return new ValidationResult("Enter a starting bid.", new[] { nameof(StartingPrice) });
                if (BidIncrement == null) yield return new ValidationResult("Enter a bid increment.", new[] { nameof(BidIncrement) });
            }
        }
    }

    public record ExistingPhoto(int Id, string Path);

    public class ListingEditorViewModel
    {
        public ListingForm Form { get; set; } = new();
        public List<CategoryOption> Categories { get; set; } = new();
        public List<ExistingPhoto> Photos { get; set; } = new();
        public string? RejectionReason { get; set; }
        public bool IsEdit => Form.Id.HasValue;
        public bool CanSubmit { get; set; }
        public int Step { get; set; } = 1;

        public static readonly string[] Conditions = { "New", "Used - Like new", "Used - Good", "Used - Fair", "Refurbished", "For parts" };
    }
}
