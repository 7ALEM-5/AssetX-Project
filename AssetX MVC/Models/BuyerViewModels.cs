using EFMigrations.Enums;

namespace AssetX_MVC.Models
{
    public class BuyerActivityRow
    {
        public string Title { get; set; } = "";
        public string Image { get; set; } = "/img/assets/placeholder.svg";
        public string Icon { get; set; } = "bi-box";
        public StatusBadge Badge { get; set; } = new("", "grey");
        public string Detail { get; set; } = "";
        public string Note { get; set; } = "";
        public DateTime? Ends { get; set; }
        public string Url { get; set; } = "";
        public string ActionText { get; set; } = "View";
        public DateTime SortDate { get; set; }
    }

    public class BuyerDashboardViewModel
    {
        public string CompanyName { get; set; } = "";
        public VerificationStatus Status { get; set; }
        public int ActiveBids { get; set; }
        public int OpenRfqs { get; set; }
        public int OffersReceived { get; set; }
        public int OpenPurchases { get; set; }
        public List<BuyerActivityRow> Activity { get; set; } = new();
        public List<ListingCardViewModel> Recommended { get; set; } = new();
    }
}
