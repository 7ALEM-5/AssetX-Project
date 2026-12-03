using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class AuctionConfigurations : IEntityTypeConfiguration<Auction>
    {
        public void Configure(EntityTypeBuilder<Auction> builder)
        {
            builder.Property(a => a.CancellationReason).HasMaxLength(500);
            builder.Property(a => a.Status).HasDefaultValue(AuctionStatus.Scheduled);
            builder.Property(a => a.RowVersion).IsRowVersion();

            builder.HasOne(a => a.Listing)
                .WithOne(l => l.Auction)
                .HasForeignKey<Auction>(a => a.ListingId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(a => a.CancellationReviewedByAdmin)
                .WithMany()
                .HasForeignKey(a => a.CancellationReviewedByAdminId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Auction_EndAfterStart", "[EndTime] > [StartTime]");
                t.HasCheckConstraint("CK_Auction_StartingPrice", "[StartingPrice] >= 0");
                t.HasCheckConstraint("CK_Auction_BidIncrement", "[BidIncrement] > 0");
                t.HasCheckConstraint("CK_Auction_DepositAmount", "[DepositAmount] >= 0");
            });
        }
    }
}
