using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EFMigrations.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessRulesAndTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Offers_RfqId",
                table: "Offers");

            migrationBuilder.AddColumn<DateTime>(
                name: "TokenExpiry",
                table: "Companies",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerificationToken",
                table: "Companies",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "TokenExpiry",
                table: "Admins",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerificationToken",
                table: "Admins",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transaction_Amount",
                table: "Transactions",
                sql: "[Amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transaction_BuyerNotSeller",
                table: "Transactions",
                sql: "[BuyerCompanyId] <> [SellerCompanyId]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Transaction_Commission",
                table: "Transactions",
                sql: "[CommissionAmount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Rfq_Quantity",
                table: "Rfqs",
                sql: "[Quantity] > 0");

            migrationBuilder.CreateIndex(
                name: "IX_Offers_RfqId_Selected",
                table: "Offers",
                column: "RfqId",
                unique: true,
                filter: "[Status] = 'Selected'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Offer_Price",
                table: "Offers",
                sql: "[Price] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Offer_Quantity",
                table: "Offers",
                sql: "[Quantity] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Listing_FixedPriceHasPrice",
                table: "Listings",
                sql: "[SaleType] <> 'FixedPrice' OR [Status] = 'Draft' OR [Price] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Listing_Price",
                table: "Listings",
                sql: "[Price] IS NULL OR [Price] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Listing_Quantity",
                table: "Listings",
                sql: "[Status] = 'Draft' OR [Quantity] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Deposit_Amount",
                table: "Deposits",
                sql: "[Amount] >= 0");

            migrationBuilder.CreateIndex(
                name: "IX_Bids_AuctionId_Won",
                table: "Bids",
                column: "AuctionId",
                unique: true,
                filter: "[Status] = 'Won'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bid_Amount",
                table: "Bids",
                sql: "[Amount] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Auction_BidIncrement",
                table: "Auctions",
                sql: "[BidIncrement] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Auction_DepositAmount",
                table: "Auctions",
                sql: "[DepositAmount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Auction_StartingPrice",
                table: "Auctions",
                sql: "[StartingPrice] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Transaction_Amount",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transaction_BuyerNotSeller",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Transaction_Commission",
                table: "Transactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Rfq_Quantity",
                table: "Rfqs");

            migrationBuilder.DropIndex(
                name: "IX_Offers_RfqId_Selected",
                table: "Offers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Offer_Price",
                table: "Offers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Offer_Quantity",
                table: "Offers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Listing_FixedPriceHasPrice",
                table: "Listings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Listing_Price",
                table: "Listings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Listing_Quantity",
                table: "Listings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Deposit_Amount",
                table: "Deposits");

            migrationBuilder.DropIndex(
                name: "IX_Bids_AuctionId_Won",
                table: "Bids");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Bid_Amount",
                table: "Bids");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Auction_BidIncrement",
                table: "Auctions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Auction_DepositAmount",
                table: "Auctions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Auction_StartingPrice",
                table: "Auctions");

            migrationBuilder.DropColumn(
                name: "TokenExpiry",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "VerificationToken",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "TokenExpiry",
                table: "Admins");

            migrationBuilder.DropColumn(
                name: "VerificationToken",
                table: "Admins");

            migrationBuilder.CreateIndex(
                name: "IX_Offers_RfqId",
                table: "Offers",
                column: "RfqId");
        }
    }
}
