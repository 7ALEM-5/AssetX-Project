namespace EFMigrations.Enums
{
    public enum VerificationStatus { Unverified, MoreInfoRequired, Verified, Rejected, Suspended }

    public enum ListingStatus { Draft, PendingReview, Published, Reserved, Sold, Rejected, Withdrawn, Expired }

    public enum SaleType { FixedPrice, Auction }

    public enum AuctionStatus { Scheduled, Active, Ended, Cancelled }

    public enum BidStatus { Active, Outbid, Won }

    public enum DepositType { Buyer, Seller }

    public enum DepositStatus { Held, Released, Forfeited }

    public enum RfqStatus { Open, Closed, Cancelled, Expired }

    public enum OfferStatus { Submitted, Selected, NotSelected }

    public enum TransactionStatus { Pending, PaymentHeld, Completed, Cancelled, Disputed }

    public enum DisputeStatus { Open, UnderReview, Resolved }
}
