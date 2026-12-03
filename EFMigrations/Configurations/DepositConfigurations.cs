using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class DepositConfigurations : IEntityTypeConfiguration<Deposit>
    {
        public void Configure(EntityTypeBuilder<Deposit> builder)
        {
            builder.Property(d => d.CreatedDate).HasDefaultValueSql("GETDATE()");
            builder.Property(d => d.Status).HasDefaultValue(DepositStatus.Held);

            builder.HasOne(d => d.Auction)
                .WithMany(a => a.Deposits)
                .HasForeignKey(d => d.AuctionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(d => d.Company)
                .WithMany(c => c.Deposits)
                .HasForeignKey(d => d.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(d => new { d.AuctionId, d.CompanyId }).IsUnique();

            builder.ToTable(t => t.HasCheckConstraint("CK_Deposit_Amount", "[Amount] >= 0"));
        }
    }
}
