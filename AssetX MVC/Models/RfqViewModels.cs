using System.ComponentModel.DataAnnotations;
using EFMigrations.Enums;

namespace AssetX_MVC.Models
{
    public class RfqForm : IValidatableObject
    {
        [Required(ErrorMessage = "Enter a title.")]
        [StringLength(200, ErrorMessage = "Keep the title under 200 characters.")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Choose a category.")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Enter the quantity you need.")]
        [Range(1, 100000, ErrorMessage = "Enter a quantity between 1 and 100,000.")]
        public int? Quantity { get; set; }

        [Required(ErrorMessage = "Choose a deadline for offers.")]
        [DataType(DataType.Date)]
        public DateTime? Deadline { get; set; }

        [Required(ErrorMessage = "Describe what you need.")]
        [StringLength(4000, MinimumLength = 20, ErrorMessage = "Describe what you need in 20 to 4,000 characters.")]
        public string Description { get; set; } = "";

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Deadline.HasValue)
            {
                var today = DateTime.Today;
                if (Deadline.Value.Date <= today)
                    yield return new ValidationResult("Pick a deadline after today.", new[] { nameof(Deadline) });
                else if (Deadline.Value.Date > today.AddDays(90))
                    yield return new ValidationResult("Pick a deadline within the next 90 days.", new[] { nameof(Deadline) });
            }
        }
    }

    public class RfqEditorViewModel
    {
        public RfqForm Form { get; set; } = new();
        public List<CategoryOption> Categories { get; set; } = new();
        public bool CanPublish { get; set; }
    }

    public class OfferForm : IValidatableObject
    {
        [Required(ErrorMessage = "Enter your total price.")]
        [Range(1, 1000000000, ErrorMessage = "Enter a valid total price.")]
        public decimal? Price { get; set; }

        [Required(ErrorMessage = "Enter how many units you can supply.")]
        [Range(1, 100000, ErrorMessage = "Enter a quantity between 1 and 100,000.")]
        public int? Quantity { get; set; }

        [DataType(DataType.Date)]
        public DateTime? ValidUntil { get; set; }

        [Required(ErrorMessage = "Describe the condition and delivery terms.")]
        [StringLength(2000, MinimumLength = 10, ErrorMessage = "Describe your terms in 10 to 2,000 characters.")]
        public string Terms { get; set; } = "";

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ValidUntil.HasValue && ValidUntil.Value.Date < DateTime.Today)
                yield return new ValidationResult("Pick today or a later date.", new[] { nameof(ValidUntil) });
        }
    }

    public class RfqCardViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public int Quantity { get; set; }
        public DateTime Deadline { get; set; }
        public DateTime CreatedDate { get; set; }
        public RfqStatus Status { get; set; }
        public int BuyerId { get; set; }
        public string BuyerName { get; set; } = "";
        public string BuyerAddress { get; set; } = "";
        public VerificationStatus BuyerStatus { get; set; }
        public int OfferCount { get; set; }
        public decimal? BestOffer { get; set; }
        public bool IsMine { get; set; }
        public bool IQuoted { get; set; }

        public string Code => Services.RfqService.Code(Id);
        public bool AcceptingOffers => Status == RfqStatus.Open && Deadline > DateTime.Now;
    }

    public class RfqIndexViewModel
    {
        public string? Q { get; set; }
        public int? Category { get; set; }
        public List<CategoryOption> Categories { get; set; } = new();
        public List<RfqCardViewModel> Rfqs { get; set; } = new();
    }

    public class OfferRow
    {
        public int Id { get; set; }
        public int SellerId { get; set; }
        public string SellerName { get; set; } = "";
        public VerificationStatus SellerStatus { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string Terms { get; set; } = "";
        public DateTime? ValidUntil { get; set; }
        public OfferStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }
        public int? TransactionId { get; set; }
        public bool IsBest { get; set; }

        public decimal UnitPrice => Quantity > 0 ? Math.Round(Price / Quantity) : Price;
    }

    public class RfqDetailsViewModel
    {
        public RfqCardViewModel Rfq { get; set; } = new();
        public List<OfferRow> Offers { get; set; } = new();
        public OfferRow? MyOffer { get; set; }
        public OfferForm Offer { get; set; } = new();
        public string Sort { get; set; } = "price";
        public bool SignedIn { get; set; }
        public VerificationStatus? ViewerStatus { get; set; }
        public int? SelectedTransactionId { get; set; }

        public bool CanQuote => SignedIn && !Rfq.IsMine && Rfq.AcceptingOffers && ViewerStatus == VerificationStatus.Verified
            && (MyOffer == null || MyOffer.Status == OfferStatus.Submitted);
    }

    public class MyRfqRow
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public int Quantity { get; set; }
        public RfqStatus Status { get; set; }
        public DateTime Deadline { get; set; }
        public int OfferCount { get; set; }
        public decimal? BestOffer { get; set; }
        public int? TransactionId { get; set; }

        public string Code => Services.RfqService.Code(Id);
    }

    public class MyOfferRow
    {
        public int RfqId { get; set; }
        public string RfqTitle { get; set; } = "";
        public string BuyerName { get; set; } = "";
        public RfqStatus RfqStatus { get; set; }
        public DateTime Deadline { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public OfferStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }
        public int? TransactionId { get; set; }
    }

    public class MyRfqsViewModel
    {
        public string Tab { get; set; } = "requests";
        public VerificationStatus Status { get; set; }
        public List<MyRfqRow> Requests { get; set; } = new();
        public List<MyOfferRow> Offers { get; set; } = new();
    }

    public static class RfqBadges
    {
        public static StatusBadge For(RfqStatus status, DateTime deadline) => status switch
        {
            RfqStatus.Open when deadline <= DateTime.Now => new("Choosing an offer", "blue"),
            RfqStatus.Open => new("Open", "green"),
            RfqStatus.Closed => new("Offer selected", "blue"),
            RfqStatus.Cancelled => new("Cancelled", "grey"),
            _ => new("Expired", "grey")
        };

        public static StatusBadge Offer(OfferStatus status) => status switch
        {
            OfferStatus.Selected => new("Selected", "green"),
            OfferStatus.NotSelected => new("Not selected", "grey"),
            _ => new("Submitted", "amber")
        };
    }
}
