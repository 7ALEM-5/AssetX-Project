using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class BidConfigurations : IEntityTypeConfiguration<Bid>
    {
        public void Configure(EntityTypeBuilder<Bid> builder)
        {
            builder.Property(b => b.BidTime).HasDefaultValueSql("GETDATE()");
            builder.Property(b => b.Status).HasDefaultValue(BidStatus.Active);

            builder.HasOne(b => b.Auction)
                .WithMany(a => a.Bids)
                .HasForeignKey(b => b.AuctionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(b => b.BidderCompany)
                .WithMany(c => c.Bids)
                .HasForeignKey(b => b.BidderCompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(b => new { b.AuctionId, b.Amount });

            builder.HasIndex(b => b.AuctionId)
                .IsUnique()
                .HasFilter("[Status] = 'Won'")
                .HasDatabaseName("IX_Bids_AuctionId_Won");

            builder.ToTable(t => t.HasCheckConstraint("CK_Bid_Amount", "[Amount] > 0"));
        }
    }
}
