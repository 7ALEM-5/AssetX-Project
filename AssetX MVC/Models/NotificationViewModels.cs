using AssetX_MVC.Services;

namespace AssetX_MVC.Models
{
    public class NotificationRow
    {
        public int Id { get; set; }
        public string Type { get; set; } = "";
        public string Message { get; set; } = "";
        public bool IsRead { get; set; }
        public DateTime CreatedDate { get; set; }
    }

    public class NotificationGroup
    {
        public string Label { get; set; } = "";
        public List<NotificationRow> Items { get; set; } = new();
    }

    public class NotificationsViewModel
    {
        public string Filter { get; set; } = "all";
        public int Total { get; set; }
        public int Unread { get; set; }
        public Dictionary<string, int> TypeCounts { get; set; } = new();
        public List<NotificationGroup> Groups { get; set; } = new();
        public int Page { get; set; } = 1;
        public bool HasMore { get; set; }
    }

    public static class NotificationLook
    {
        public static readonly (string Key, string Type, string Label)[] Filters =
        {
            ("transactions", NotificationTypes.Transaction, "Transactions"),
            ("auctions", NotificationTypes.Auction, "Auctions"),
            ("rfqs", NotificationTypes.Rfq, "RFQs"),
            ("listings", NotificationTypes.Listing, "Listings"),
            ("disputes", NotificationTypes.Dispute, "Disputes"),
            ("account", NotificationTypes.Account, "Account")
        };

        public static string Icon(string type) => type switch
        {
            NotificationTypes.Listing => "bi-check2-circle",
            NotificationTypes.Transaction => "bi-arrow-left-right",
            NotificationTypes.Auction => "bi-hammer",
            NotificationTypes.Rfq => "bi-file-earmark-text",
            NotificationTypes.Dispute => "bi-shield-exclamation",
            _ => "bi-building"
        };

        public static string Label(string type) => type switch
        {
            NotificationTypes.Rfq => "RFQ",
            _ => type
        };

        public static (string Text, string Url) Link(string type) => type switch
        {
            NotificationTypes.Listing => ("View listings", "/Listings"),
            NotificationTypes.Transaction => ("View transactions", "/Transactions"),
            NotificationTypes.Auction => ("View auctions", "/Auctions/MyBids"),
            NotificationTypes.Rfq => ("View requests", "/Rfqs/Mine"),
            NotificationTypes.Dispute => ("View transactions", "/Transactions"),
            _ => ("View profile", "/Dashboard")
        };
    }
}
