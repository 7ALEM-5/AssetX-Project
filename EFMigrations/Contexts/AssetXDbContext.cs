using EFMigrations.Entities;
using EFMigrations.Enums;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace EFMigrations.Contexts
{
    public class AssetXDbContext : DbContext
    {
        public AssetXDbContext()
        {
        }

        public AssetXDbContext(DbContextOptions<AssetXDbContext> options) : base(options)
        {
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
                optionsBuilder.UseSqlServer("Server=.;Database=AssetXDb;Trusted_Connection=True;TrustServerCertificate=True");
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            configurationBuilder.Properties<decimal>().HavePrecision(18, 2);

            configurationBuilder.Properties<VerificationStatus>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<ListingStatus>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<SaleType>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<AuctionStatus>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<BidStatus>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<DepositType>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<DepositStatus>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<RfqStatus>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<OfferStatus>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<TransactionStatus>().HaveConversion<string>().HaveMaxLength(20);
            configurationBuilder.Properties<DisputeStatus>().HaveConversion<string>().HaveMaxLength(20);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        }

        public DbSet<Admin> Admins { get; set; }
        public DbSet<Company> Companies { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Listing> Listings { get; set; }
        public DbSet<ListingImage> ListingImages { get; set; }
        public DbSet<Auction> Auctions { get; set; }
        public DbSet<Bid> Bids { get; set; }
        public DbSet<Deposit> Deposits { get; set; }
        public DbSet<Rfq> Rfqs { get; set; }
        public DbSet<Offer> Offers { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Dispute> Disputes { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<AdminActionLog> AdminActionLogs { get; set; }
    }
}
