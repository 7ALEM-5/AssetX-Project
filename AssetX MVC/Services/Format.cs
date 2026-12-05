using System.Globalization;
using EFMigrations.Enums;

namespace AssetX_MVC.Services
{
    public static class Format
    {
        private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

        public static string Egp(decimal? amount) =>
            amount == null ? "—" : "EGP " + amount.Value.ToString("N0", Culture);

        public static string Number(decimal amount) => amount.ToString("N0", Culture);

        public static string Date(DateTime value) => value.ToString("d MMM yyyy", Culture);

        public static string DateTime(DateTime value) => value.ToString("d MMM yyyy, h:mm tt", Culture);

        public static string Ago(DateTime value)
        {
            var span = System.DateTime.Now - value;
            if (span.TotalMinutes < 1) return "Just now";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} min ago";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours} h ago";
            if (span.TotalDays < 2) return "Yesterday";
            if (span.TotalDays < 7) return $"{(int)span.TotalDays} days ago";
            return Date(value);
        }

        public static string TimeLeft(DateTime end)
        {
            var span = end - System.DateTime.Now;
            if (span <= TimeSpan.Zero) return "Ended";
            if (span.TotalDays >= 1) return $"{(int)span.TotalDays}d {span.Hours}h";
            if (span.TotalHours >= 1) return $"{(int)span.TotalHours}h {span.Minutes}m";
            return $"{Math.Max(1, (int)span.TotalMinutes)}m";
        }

        public static string Count(int count, string singular, string plural) =>
            $"{count.ToString("N0", Culture)} {(count == 1 ? singular : plural)}";

        public static string Initials(string name)
        {
            var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
            return (parts[0][..1] + parts[1][..1]).ToUpperInvariant();
        }

        public static string SaleType(SaleType type) => type == EFMigrations.Enums.SaleType.Auction ? "Auction" : "Fixed price";

        public static string ListingStatus(ListingStatus status) => status switch
        {
            EFMigrations.Enums.ListingStatus.PendingReview => "Pending review",
            _ => status.ToString()
        };

        public static string Verification(VerificationStatus status) => status switch
        {
            VerificationStatus.MoreInfoRequired => "More info required",
            VerificationStatus.Unverified => "Not verified yet",
            _ => status.ToString()
        };
    }
}
