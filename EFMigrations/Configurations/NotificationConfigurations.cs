using EFMigrations.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class NotificationConfigurations : IEntityTypeConfiguration<Notification>
    {
        public void Configure(EntityTypeBuilder<Notification> builder)
        {
            builder.Property(n => n.Type).HasMaxLength(50);
            builder.Property(n => n.Message).HasMaxLength(1000);
            builder.Property(n => n.CreatedDate).HasDefaultValueSql("GETDATE()");

            builder.HasOne(n => n.Company)
                .WithMany(c => c.Notifications)
                .HasForeignKey(n => n.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
