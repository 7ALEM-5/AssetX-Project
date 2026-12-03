using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class RfqConfigurations : IEntityTypeConfiguration<Rfq>
    {
        public void Configure(EntityTypeBuilder<Rfq> builder)
        {
            builder.ToTable("Rfqs", t => t.HasCheckConstraint("CK_Rfq_Quantity", "[Quantity] > 0"));

            builder.Property(r => r.Title).HasMaxLength(200);
            builder.Property(r => r.Description).HasMaxLength(4000);
            builder.Property(r => r.CreatedDate).HasDefaultValueSql("GETDATE()");
            builder.Property(r => r.Status).HasDefaultValue(RfqStatus.Open);

            builder.HasOne(r => r.BuyerCompany)
                .WithMany(c => c.Rfqs)
                .HasForeignKey(r => r.BuyerCompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(r => r.Category)
                .WithMany(c => c.Rfqs)
                .HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
