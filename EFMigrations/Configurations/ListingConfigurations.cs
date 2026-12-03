using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class ListingConfigurations : IEntityTypeConfiguration<Listing>
    {
        public void Configure(EntityTypeBuilder<Listing> builder)
        {
            builder.Property(l => l.Title).HasMaxLength(200);
            builder.Property(l => l.Description).HasMaxLength(4000);
            builder.Property(l => l.Condition).HasMaxLength(50);
            builder.Property(l => l.Location).HasMaxLength(200);
            builder.Property(l => l.RejectionReason).HasMaxLength(500);

            builder.Property(l => l.CreatedDate).HasDefaultValueSql("GETDATE()");
            builder.Property(l => l.Status).HasDefaultValue(ListingStatus.Draft);

            builder.Property(l => l.RowVersion).IsRowVersion();

            builder.HasOne(l => l.SellerCompany)
                .WithMany(c => c.Listings)
                .HasForeignKey(l => l.SellerCompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(l => l.Category)
                .WithMany(c => c.Listings)
                .HasForeignKey(l => l.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(l => l.ModeratedByAdmin)
                .WithMany()
                .HasForeignKey(l => l.ModeratedByAdminId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(l => new { l.Status, l.CategoryId });

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Listing_Quantity", "[Status] = 'Draft' OR [Quantity] > 0");
                t.HasCheckConstraint("CK_Listing_Price", "[Price] IS NULL OR [Price] >= 0");
                t.HasCheckConstraint("CK_Listing_FixedPriceHasPrice",
                    "[SaleType] <> 'FixedPrice' OR [Status] = 'Draft' OR [Price] IS NOT NULL");
            });
        }
    }
}
