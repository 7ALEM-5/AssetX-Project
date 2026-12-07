using AssetX_MVC.Models;
using EFMigrations.Entities;
using EFMigrations.Enums;

namespace AssetX_MVC.Data
{
    public static class ListingQueries
    {
        public static IQueryable<Listing> Visible(this IQueryable<Listing> listings) =>
            listings.Where(l => l.Status == ListingStatus.Published
                && l.SellerCompany.VerificationStatus != VerificationStatus.Suspended);

        public static IQueryable<MyListingRow> ToMyRows(this IQueryable<Listing> listings) =>
            listings.Select(l => new MyListingRow
            {
                Id = l.Id,
                Title = l.Title,
                CategoryName = l.Category.Name,
                Condition = l.Condition,
                Quantity = l.Quantity,
                SaleType = l.SaleType,
                Status = l.Status,
                Price = l.SaleType == SaleType.Auction && l.Auction != null
                    ? (l.Auction.Bids.Max(b => (decimal?)b.Amount) ?? l.Auction.StartingPrice)
                    : l.Price,
                BidCount = l.Auction != null ? l.Auction.Bids.Count : 0,
                RejectionReason = l.RejectionReason,
                ImagePath = l.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault(),
                CreatedDate = l.CreatedDate,
                OpenTransactionId = l.Transactions
                    .Where(t => t.Status != TransactionStatus.Cancelled)
                    .Select(t => (int?)t.Id)
                    .FirstOrDefault()
            });

        public static IQueryable<ListingCardViewModel> ToCards(this IQueryable<Listing> listings) =>
            listings.Select(l => new ListingCardViewModel
            {
                Id = l.Id,
                Title = l.Title,
                CategoryName = l.Category.Name,
                Condition = l.Condition,
                Quantity = l.Quantity,
                Location = l.Location,
                SaleType = l.SaleType,
                Status = l.Status,
                Price = l.SaleType == SaleType.Auction && l.Auction != null
                    ? (l.Auction.Bids.Max(b => (decimal?)b.Amount) ?? l.Auction.StartingPrice)
                    : l.Price,
                BidCount = l.Auction != null ? l.Auction.Bids.Count : 0,
                AuctionEnds = l.Auction != null ? l.Auction.EndTime : null,
                AuctionId = l.Auction != null ? (int?)l.Auction.Id : null,
                ImagePath = l.Images.OrderBy(i => i.Id).Select(i => i.ImagePath).FirstOrDefault(),
                SellerId = l.SellerCompanyId,
                SellerName = l.SellerCompany.Name,
                SellerStatus = l.SellerCompany.VerificationStatus,
                CreatedDate = l.CreatedDate
            });
    }
}
