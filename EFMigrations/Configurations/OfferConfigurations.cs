using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class OfferConfigurations : IEntityTypeConfiguration<Offer>
    {
        public void Configure(EntityTypeBuilder<Offer> builder)
        {
            builder.Property(o => o.Terms).HasMaxLength(2000);
            builder.Property(o => o.CreatedDate).HasDefaultValueSql("GETDATE()");
            builder.Property(o => o.Status).HasDefaultValue(OfferStatus.Submitted);

            builder.HasOne(o => o.Rfq)
                .WithMany(r => r.Offers)
                .HasForeignKey(o => o.RfqId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(o => o.SellerCompany)
                .WithMany(c => c.Offers)
                .HasForeignKey(o => o.SellerCompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(o => o.RfqId)
                .IsUnique()
                .HasFilter("[Status] = 'Selected'")
                .HasDatabaseName("IX_Offers_RfqId_Selected");

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Offer_Quantity", "[Quantity] > 0");
                t.HasCheckConstraint("CK_Offer_Price", "[Price] >= 0");
            });
        }
    }
}
