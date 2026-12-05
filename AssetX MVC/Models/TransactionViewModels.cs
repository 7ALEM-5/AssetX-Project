using System.ComponentModel.DataAnnotations;
using EFMigrations.Enums;

namespace AssetX_MVC.Models
{
    public class BuyViewModel
    {
        public ListingCardViewModel Listing { get; set; } = new();
        public string SellerAddress { get; set; } = "";
        public bool CanBuy { get; set; }
        public string? Problem { get; set; }
    }

    public class TransactionRow
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string? ImagePath { get; set; }
        public decimal Amount { get; set; }
        public TransactionStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }
        public string CounterpartyName { get; set; } = "";
        public bool IAmBuyer { get; set; }
        public string Source { get; set; } = "";

        public string Image => ImagePath ?? "/img/assets/placeholder.svg";
    }

    public class TransactionsIndexViewModel
    {
        public string Tab { get; set; } = "all";
        public List<TransactionRow> Rows { get; set; } = new();
        public int BuyingCount { get; set; }
        public int SellingCount { get; set; }
    }

    public record TimelineEntry(string Title, string Text, DateTime? Date, bool Done);

    public class DisputeInfo
    {
        public string Reason { get; set; } = "";
        public DisputeStatus Status { get; set; }
        public string? Resolution { get; set; }
        public DateTime CreatedDate { get; set; }
        public string FiledBy { get; set; } = "";
    }

    public class TransactionDetailsViewModel
    {
        public int Id { get; set; }
        public string Code => $"TX-{CreatedDate:yyyy}-{Id:D4}";
        public TransactionStatus Status { get; set; }
        public decimal Amount { get; set; }
        public decimal Commission { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? CompletedDate { get; set; }
        public int? ListingId { get; set; }
        public string Title { get; set; } = "";
        public string Condition { get; set; } = "";
        public int Quantity { get; set; }
        public string? ImagePath { get; set; }
        public string Source { get; set; } = "";
        public int BuyerId { get; set; }
        public string BuyerName { get; set; } = "";
        public string BuyerAddress { get; set; } = "";
        public string BuyerEmail { get; set; } = "";
        public string BuyerPhone { get; set; } = "";
        public int SellerId { get; set; }
        public string SellerName { get; set; } = "";
        public string SellerAddress { get; set; } = "";
        public string SellerEmail { get; set; } = "";
        public string SellerPhone { get; set; } = "";
        public bool IAmBuyer { get; set; }
        public List<DisputeInfo> Disputes { get; set; } = new();
        public List<TimelineEntry> Timeline { get; set; } = new();

        public string Image => ImagePath ?? "/img/assets/placeholder.svg";
        public bool CanConfirm => IAmBuyer && Status == TransactionStatus.PaymentHeld;
        public bool CanDispute => Status == TransactionStatus.PaymentHeld;
    }

    public class DisputeForm
    {
        [Required(ErrorMessage = "Tell us what went wrong.")]
        [StringLength(2000, MinimumLength = 15, ErrorMessage = "Write at least 15 characters so the admin can review it.")]
        public string Reason { get; set; } = "";
    }

    public static class TransactionBadges
    {
        public static StatusBadge For(TransactionStatus status) => status switch
        {
            TransactionStatus.PaymentHeld => new("Payment held", "blue"),
            TransactionStatus.Completed => new("Completed", "green"),
            TransactionStatus.Cancelled => new("Cancelled", "grey"),
            TransactionStatus.Disputed => new("Disputed", "red"),
            _ => new("Pending", "amber")
        };
    }
}
