using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class DisputeConfigurations : IEntityTypeConfiguration<Dispute>
    {
        public void Configure(EntityTypeBuilder<Dispute> builder)
        {
            builder.Property(d => d.Reason).HasMaxLength(2000);
            builder.Property(d => d.Resolution).HasMaxLength(2000);
            builder.Property(d => d.CreatedDate).HasDefaultValueSql("GETDATE()");
            builder.Property(d => d.Status).HasDefaultValue(DisputeStatus.Open);

            builder.HasOne(d => d.Transaction)
                .WithMany(t => t.Disputes)
                .HasForeignKey(d => d.TransactionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(d => d.FiledByCompany)
                .WithMany(c => c.FiledDisputes)
                .HasForeignKey(d => d.FiledByCompanyId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(d => d.HandledByAdmin)
                .WithMany()
                .HasForeignKey(d => d.HandledByAdminId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
