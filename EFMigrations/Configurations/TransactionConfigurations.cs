using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class TransactionConfigurations : IEntityTypeConfiguration<Transaction>
    {
        public void Configure(EntityTypeBuilder<Transaction> builder)
        {
            builder.Property(t => t.CreatedDate).HasDefaultValueSql("GETDATE()");
            builder.Property(t => t.Status).HasDefaultValue(TransactionStatus.Pending);

            builder.HasOne(t => t.BuyerCompany)
                .WithMany(c => c.Purchases)
                .HasForeignKey(t => t.BuyerCompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.SellerCompany)
                .WithMany(c => c.Sales)
                .HasForeignKey(t => t.SellerCompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.Listing)
                .WithMany(l => l.Transactions)
                .HasForeignKey(t => t.ListingId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.Auction)
                .WithOne(a => a.Transaction)
                .HasForeignKey<Transaction>(t => t.AuctionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.Offer)
                .WithOne(o => o.Transaction)
                .HasForeignKey<Transaction>(t => t.OfferId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(t => t.ListingId)
                .IsUnique()
                .HasFilter("[ListingId] IS NOT NULL AND [Status] <> 'Cancelled'")
                .HasDatabaseName("IX_Transactions_ListingId_Active");

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Transaction_BuyerNotSeller", "[BuyerCompanyId] <> [SellerCompanyId]");
                t.HasCheckConstraint("CK_Transaction_Amount", "[Amount] >= 0");
                t.HasCheckConstraint("CK_Transaction_Commission", "[CommissionAmount] >= 0");
            });
        }
    }
}
