using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class CompanyConfigurations : IEntityTypeConfiguration<Company>
    {
        public void Configure(EntityTypeBuilder<Company> builder)
        {
            builder.Property(c => c.Name).HasMaxLength(200);
            builder.Property(c => c.Email).HasMaxLength(256);
            builder.Property(c => c.PasswordHash).HasMaxLength(500);
            builder.Property(c => c.Phone).HasMaxLength(20);
            builder.Property(c => c.Address).HasMaxLength(300);
            builder.Property(c => c.RejectionReason).HasMaxLength(500);
            builder.Property(c => c.SuspensionReason).HasMaxLength(500);
            builder.Property(c => c.VerificationToken).HasMaxLength(200);

            builder.Property(c => c.CreatedDate).HasDefaultValueSql("GETDATE()");

            builder.Property(c => c.VerificationStatus).HasDefaultValue(VerificationStatus.Unverified);

            builder.HasIndex(c => c.Email).IsUnique();

            builder.HasOne(c => c.VerifiedByAdmin)
                .WithMany()
                .HasForeignKey(c => c.VerifiedByAdminId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
