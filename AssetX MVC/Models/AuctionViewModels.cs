using System.ComponentModel.DataAnnotations;
using EFMigrations.Enums;

namespace AssetX_MVC.Models
{
    public class AuctionsIndexViewModel
    {
        public string Sort { get; set; } = "ending";
        public List<ListingCardViewModel> Live { get; set; } = new();
        public int EndingToday { get; set; }
        public int TotalBids { get; set; }
    }

    public class BidForm
    {
        [Required(ErrorMessage = "Enter your bid.")]
        [Range(1, 1000000000, ErrorMessage = "Enter a valid amount.")]
        public decimal? Amount { get; set; }

        public bool AcceptDeposit { get; set; }
    }

    public class BidHistoryRow
    {
        public int Number { get; set; }
        public int BidderId { get; set; }
        public string BidderName { get; set; } = "";
        public VerificationStatus BidderStatus { get; set; }
        public decimal Amount { get; set; }
        public DateTime Time { get; set; }
        public bool IsMine { get; set; }
        public bool IsTop { get; set; }
    }

    public class AuctionDetailsViewModel
    {
        public int Id { get; set; }
        public int ListingId { get; set; }
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Condition { get; set; } = "";
        public int Quantity { get; set; }
        public string Location { get; set; } = "";
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = "";
        public List<string> Images { get; set; } = new();
        public int SellerId { get; set; }
        public string SellerName { get; set; } = "";
        public VerificationStatus SellerStatus { get; set; }
        public AuctionStatus Status { get; set; }
        public ListingStatus ListingStatus { get; set; }
        public decimal StartingPrice { get; set; }
        public decimal BidIncrement { get; set; }
        public decimal DepositAmount { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public List<BidHistoryRow> Bids { get; set; } = new();
        public bool IsOwner { get; set; }
        public bool SignedIn { get; set; }
        public VerificationStatus? ViewerStatus { get; set; }
        public DepositStatus? MyDeposit { get; set; }
        public int? TransactionId { get; set; }
        public BidForm Bid { get; set; } = new();

        public decimal? Highest => Bids.Count > 0 ? Bids[0].Amount : null;
        public decimal MinimumBid => Highest.HasValue ? Highest.Value + BidIncrement : StartingPrice;
        public bool Live => Status == AuctionStatus.Active && EndTime > DateTime.Now && ListingStatus == ListingStatus.Published;
        public bool IAmLeading => Bids.Count > 0 && Bids[0].IsMine;
        public bool IHaveBid => Bids.Any(b => b.IsMine);
        public BidHistoryRow? Winner => Status == AuctionStatus.Ended && Bids.Count > 0 ? Bids[0] : null;
        public bool NeedsDeposit => MyDeposit == null && DepositAmount > 0;
    }

    public enum MyBidState { Leading, Outbid, Won, Lost, Cancelled }

    public class MyBidRow
    {
        public int AuctionId { get; set; }
        public string Title { get; set; } = "";
        public string? ImagePath { get; set; }
        public decimal MyBid { get; set; }
        public decimal Highest { get; set; }
        public decimal Increment { get; set; }
        public int BidCount { get; set; }
        public DateTime EndTime { get; set; }
        public MyBidState State { get; set; }
        public int? TransactionId { get; set; }

        public string Image => ImagePath ?? "/img/assets/placeholder.svg";
        public bool Open => State is MyBidState.Leading or MyBidState.Outbid;
    }

    public class DepositRow
    {
        public int AuctionId { get; set; }
        public string Title { get; set; } = "";
        public decimal Amount { get; set; }
        public DepositStatus Status { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? ReleasedDate { get; set; }
    }

    public class MyBidsViewModel
    {
        public string Tab { get; set; } = "active";
        public int ActiveCount { get; set; }
        public int WonCount { get; set; }
        public int EndedCount { get; set; }
        public int Leading { get; set; }
        public int Outbid { get; set; }
        public decimal DepositsHeld { get; set; }
        public List<MyBidRow> Rows { get; set; } = new();
        public List<DepositRow> Deposits { get; set; } = new();
    }

    public static class BidBadges
    {
        public static StatusBadge For(MyBidState state) => state switch
        {
            MyBidState.Leading => new("Highest bid", "green"),
            MyBidState.Outbid => new("Outbid", "amber"),
            MyBidState.Won => new("Won", "blue"),
            MyBidState.Cancelled => new("Cancelled", "grey"),
            _ => new("Ended", "grey")
        };

        public static StatusBadge Deposit(DepositStatus status) => status switch
        {
            DepositStatus.Held => new("Held", "amber"),
            DepositStatus.Released => new("Returned", "green"),
            _ => new("Forfeited", "red")
        };
    }
}
