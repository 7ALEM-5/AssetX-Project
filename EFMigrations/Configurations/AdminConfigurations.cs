using EFMigrations.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class AdminConfigurations : IEntityTypeConfiguration<Admin>
    {
        public void Configure(EntityTypeBuilder<Admin> builder)
        {
            builder.Property(a => a.Name).HasMaxLength(100);
            builder.Property(a => a.Email).HasMaxLength(256);
            builder.Property(a => a.PasswordHash).HasMaxLength(500);
            builder.Property(a => a.VerificationToken).HasMaxLength(200);

            builder.HasIndex(a => a.Email).IsUnique();
        }
    }
}
