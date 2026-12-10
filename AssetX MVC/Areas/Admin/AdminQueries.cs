using AssetX_MVC.Models;
using EFMigrations.Entities;
using EFMigrations.Enums;

namespace AssetX_MVC.Areas.Admin
{
    public static class AdminQueries
    {
        public static readonly VerificationStatus[] QueueStatuses = { VerificationStatus.Unverified, VerificationStatus.MoreInfoRequired };

        public static IQueryable<AdminCompanyRow> ToAdminRows(this IQueryable<Company> companies) =>
            companies.Select(c => new AdminCompanyRow
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                Address = c.Address,
                Status = c.VerificationStatus,
                EmailVerified = c.EmailVerified,
                CreatedDate = c.CreatedDate,
                Listings = c.Listings.Count(l => l.Status != ListingStatus.Draft),
                Deals = c.Purchases.Count + c.Sales.Count
            });

        public static IQueryable<AdminListingRow> ToAdminRows(this IQueryable<Listing> listings) =>
            listings.Select(l => new AdminListingRow
            {
                Id = l.Id,
                Title = l.Title,
                ImagePath = l.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault(),
                Condition = l.Condition,
                Quantity = l.Quantity,
                SaleType = l.SaleType,
                Status = l.Status,
                Price = l.SaleType == SaleType.Auction && l.Auction != null ? l.Auction.StartingPrice : l.Price,
                CategoryName = l.Category.Name,
                SellerId = l.SellerCompanyId,
                SellerName = l.SellerCompany.Name,
                SellerStatus = l.SellerCompany.VerificationStatus,
                CreatedDate = l.CreatedDate
            });

        public static IQueryable<AdminAuctionRow> ToAdminRows(this IQueryable<Auction> auctions) =>
            auctions.Select(a => new AdminAuctionRow
            {
                Id = a.Id,
                Title = a.Listing.Title,
                ImagePath = a.Listing.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault(),
                Condition = a.Listing.Condition,
                Quantity = a.Listing.Quantity,
                SellerName = a.Listing.SellerCompany.Name,
                Bids = a.Bids.Count,
                HighBid = a.Bids.Max(b => (decimal?)b.Amount) ?? a.StartingPrice,
                EndTime = a.EndTime,
                Status = a.Status
            });

        public static IQueryable<AdminRfqRow> ToAdminRows(this IQueryable<Rfq> rfqs) =>
            rfqs.Select(r => new AdminRfqRow
            {
                Id = r.Id,
                Title = r.Title,
                CategoryName = r.Category.Name,
                Quantity = r.Quantity,
                BuyerName = r.BuyerCompany.Name,
                Offers = r.Offers.Count,
                Deadline = r.Deadline,
                Status = r.Status
            });

        public static IQueryable<AdminLogRow> ToAdminRows(this IQueryable<AdminActionLog> logs) =>
            logs.Select(l => new AdminLogRow
            {
                AdminName = l.Admin.Name,
                ActionType = l.ActionType,
                TargetType = l.TargetType,
                TargetId = l.TargetId,
                Reason = l.Reason,
                CreatedDate = l.CreatedDate
            });
    }
}
