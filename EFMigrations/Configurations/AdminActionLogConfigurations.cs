using EFMigrations.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EFMigrations.Configurations
{
    internal class AdminActionLogConfigurations : IEntityTypeConfiguration<AdminActionLog>
    {
        public void Configure(EntityTypeBuilder<AdminActionLog> builder)
        {
            builder.Property(l => l.ActionType).HasMaxLength(50);
            builder.Property(l => l.TargetType).HasMaxLength(50);
            builder.Property(l => l.Reason).HasMaxLength(1000);
            builder.Property(l => l.CreatedDate).HasDefaultValueSql("GETDATE()");

            builder.HasOne(l => l.Admin)
                .WithMany(a => a.ActionLogs)
                .HasForeignKey(l => l.AdminId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
