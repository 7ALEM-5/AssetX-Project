using AssetX_MVC.Services;
using EFMigrations.Contexts;
using EFMigrations.Entities;
using EFMigrations.Enums;

namespace AssetX_MVC.Data
{
    public static class SeedData
    {
        public const string DemoPassword = "AssetX-Demo-2026";
        public const string AdminEmail = "admin@assetx.test";

        public static void Run(AssetXDbContext db)
        {
            if (!db.Companies.Any()) Core(db);
            if (!db.Rfqs.Any()) Rfqs(db);
        }

        private static void Core(AssetXDbContext db)
        {
            var now = DateTime.Now;
            var hash = Passwords.Hash(DemoPassword);

            var admin = new Admin { Name = "Platform Admin", Email = AdminEmail, PasswordHash = hash };
            db.Admins.Add(admin);

            var servers = new Category { Name = "Servers" };
            var computers = new Category { Name = "Computers" };
            var networking = new Category { Name = "Networking" };
            var monitors = new Category { Name = "Monitors" };
            var storage = new Category { Name = "Storage" };
            var printers = new Category { Name = "Printers" };
            db.Categories.AddRange(servers, computers, networking, monitors, storage, printers);

            Company NewCompany(string name, string email, string phone, string address, VerificationStatus status, int daysAgo) => new()
            {
                Name = name,
                Email = email,
                EmailVerified = true,
                PasswordHash = hash,
                Phone = phone,
                Address = address,
                CreatedDate = now.AddDays(-daysAgo),
                VerificationStatus = status,
                VerificationDate = status == VerificationStatus.Verified ? now.AddDays(-daysAgo + 2) : null,
                VerifiedByAdmin = status == VerificationStatus.Verified ? admin : null
            };

            var nileTech = NewCompany("Nile Tech Solutions", "sales@niletech.test", "+20 2 2345 6789", "Nasr City, Cairo, Egypt", VerificationStatus.Verified, 120);
            var cairoHub = NewCompany("Cairo Startup Hub", "procurement@cairohub.test", "+20 2 2789 1122", "Maadi, Cairo, Egypt", VerificationStatus.Verified, 90);
            var delta = NewCompany("Delta Systems", "info@deltasystems.test", "+20 40 333 4455", "Tanta, Gharbia, Egypt", VerificationStatus.Verified, 75);
            var cairoDevices = NewCompany("Cairo Devices", "hello@cairodevices.test", "+20 2 2555 0101", "Heliopolis, Cairo, Egypt", VerificationStatus.Verified, 60);
            var smartEquip = NewCompany("Smart Equip Co.", "team@smartequip.test", "+20 3 488 9900", "Smouha, Alexandria, Egypt", VerificationStatus.Verified, 45);
            var gizaTech = NewCompany("Giza Tech Services", "contact@gizatech.test", "+20 2 3570 4411", "Dokki, Giza, Egypt", VerificationStatus.Unverified, 3);
            var nileOffice = NewCompany("Nile Office IT", "it@nileoffice.test", "+20 3 422 7788", "Sidi Gaber, Alexandria, Egypt", VerificationStatus.MoreInfoRequired, 6);
            db.Companies.AddRange(nileTech, cairoHub, delta, cairoDevices, smartEquip, gizaTech, nileOffice);

            Listing NewListing(Company seller, Category category, string title, string description, string condition, int quantity,
                string location, SaleType saleType, decimal? price, ListingStatus status, int daysAgo, params string[] images)
            {
                var listing = new Listing
                {
                    SellerCompany = seller,
                    Category = category,
                    Title = title,
                    Description = description,
                    Condition = condition,
                    Quantity = quantity,
                    Location = location,
                    SaleType = saleType,
                    Price = price,
                    Status = status,
                    CreatedDate = now.AddDays(-daysAgo),
                    ModeratedByAdmin = status == ListingStatus.Published ? admin : null
                };
                foreach (var image in images)
                    listing.Images.Add(new ListingImage { ImagePath = "/img/assets/" + image });
                db.Listings.Add(listing);
                return listing;
            }

            var r740 = NewListing(nileTech, servers, "Dell PowerEdge R740 Server",
                "Dell PowerEdge R740 rack servers pulled from a data center refresh. Each unit has dual Intel Xeon Silver processors, 64 GB RAM and redundant power supplies. Rails are included. Fully tested and ready for virtualization or file serving.",
                "Used - Good", 12, "Cairo, Egypt", SaleType.Auction, null, ListingStatus.Published, 4, "server.svg", "server-rear.svg");

            NewListing(nileTech, computers, "Business Laptop Batch",
                "Batch of 25 business laptops with Intel Core i5 processors, 16 GB RAM and 512 GB SSD. Batteries hold at least 80% of their original capacity. Supplied wiped with chargers.",
                "Refurbished", 25, "Giza, Egypt", SaleType.FixedPrice, 437500m, ListingStatus.Published, 6, "laptops.svg");

            NewListing(delta, networking, "Managed Network Switches",
                "48-port gigabit managed switches with 4 SFP+ uplinks. Removed from a branch office network upgrade. Factory reset and tested.",
                "Used - Good", 10, "Cairo, Egypt", SaleType.FixedPrice, 60000m, ListingStatus.Published, 8, "switch.svg");

            var monitorsListing = NewListing(cairoDevices, monitors, "Office Monitors 24\"",
                "Full HD 24-inch IPS office monitors with height-adjustable stands and HDMI and DisplayPort inputs. Light signs of use on the bezels, no dead pixels.",
                "Used - Good", 40, "Giza, Egypt", SaleType.Auction, null, ListingStatus.Published, 3, "monitor.svg");

            NewListing(smartEquip, storage, "Synology 8-Bay NAS Units",
                "Synology 8-bay NAS units without drives. Firmware updated, fans replaced last year. Suitable for backups and shared office storage.",
                "Refurbished", 4, "Alexandria, Egypt", SaleType.FixedPrice, 72000m, ListingStatus.Published, 10, "nas.svg");

            NewListing(delta, computers, "Desktop PCs for Office Use",
                "Small form factor office desktops with Intel Core i5, 8 GB RAM and 256 GB SSD. Windows license stickers present. Keyboards and mice not included.",
                "Used - Fair", 30, "Cairo, Egypt", SaleType.FixedPrice, 255000m, ListingStatus.Published, 12, "desktop.svg");

            NewListing(cairoDevices, printers, "Laser Printers, A4 Mono",
                "Monochrome A4 laser printers with network cards and duplex units. Toner at about half. Page counts under 40,000.",
                "Used - Good", 6, "Cairo, Egypt", SaleType.FixedPrice, 27000m, ListingStatus.Published, 14, "printer.svg");

            var ciscoListing = NewListing(nileTech, networking, "Cisco Catalyst 2960-X Switch Stack",
                "Stack of Cisco Catalyst 2960-X 24-port switches with stacking modules and cables. Running the latest supported IOS.",
                "Used - Good", 10, "Cairo, Egypt", SaleType.Auction, null, ListingStatus.Published, 2, "switch.svg");

            NewListing(smartEquip, servers, "HPE ProLiant DL380 Gen10",
                "HPE ProLiant DL380 Gen10 servers with a single Xeon Gold processor and 128 GB RAM. Smart Array controller included. Drive caddies for 8 bays.",
                "Refurbished", 3, "Alexandria, Egypt", SaleType.FixedPrice, 186000m, ListingStatus.Published, 5, "server.svg");

            NewListing(nileTech, servers, "Rack Server Bundle",
                "Mixed bundle of 1U rack servers for lab or testing environments.",
                "Used - Fair", 12, "Cairo, Egypt", SaleType.FixedPrice, 96000m, ListingStatus.PendingReview, 1, "server.svg");

            NewListing(nileTech, networking, "Core Switch Stack",
                "Draft listing for a core switch pair.",
                "Used - Good", 2, "Cairo, Egypt", SaleType.FixedPrice, 62500m, ListingStatus.Draft, 1, "switch.svg");

            var r740Auction = new Auction
            {
                Listing = r740,
                StartingPrice = 120000m,
                BidIncrement = 2500m,
                DepositAmount = 6000m,
                StartTime = now.AddDays(-3),
                EndTime = now.AddHours(2).AddMinutes(14),
                Status = AuctionStatus.Active
            };
            var monitorsAuction = new Auction
            {
                Listing = monitorsListing,
                StartingPrice = 150000m,
                BidIncrement = 5000m,
                DepositAmount = 7500m,
                StartTime = now.AddDays(-2),
                EndTime = now.AddDays(6).AddHours(22),
                Status = AuctionStatus.Active
            };
            var ciscoAuction = new Auction
            {
                Listing = ciscoListing,
                StartingPrice = 45000m,
                BidIncrement = 1000m,
                DepositAmount = 2500m,
                StartTime = now.AddDays(-1),
                EndTime = now.AddDays(4).AddHours(3),
                Status = AuctionStatus.Active
            };
            db.Auctions.AddRange(r740Auction, monitorsAuction, ciscoAuction);

            void AddBids(Auction auction, params (Company bidder, decimal amount, double hoursAgo)[] bids)
            {
                for (var i = 0; i < bids.Length; i++)
                {
                    var (bidder, amount, hoursAgo) = bids[i];
                    db.Bids.Add(new Bid
                    {
                        Auction = auction,
                        BidderCompany = bidder,
                        Amount = amount,
                        BidTime = now.AddHours(-hoursAgo),
                        Status = i == bids.Length - 1 ? BidStatus.Active : BidStatus.Outbid
                    });
                }
                foreach (var bidder in bids.Select(b => b.bidder).Distinct())
                {
                    db.Deposits.Add(new Deposit
                    {
                        Auction = auction,
                        Company = bidder,
                        DepositType = DepositType.Buyer,
                        Amount = auction.DepositAmount,
                        Status = DepositStatus.Held,
                        CreatedDate = now.AddHours(-bids.Where(b => b.bidder == bidder).Max(b => b.hoursAgo))
                    });
                }
            }

            AddBids(r740Auction,
                (cairoHub, 120000m, 60), (delta, 122500m, 50), (smartEquip, 125000m, 40),
                (cairoDevices, 127500m, 30), (delta, 130000m, 20), (cairoHub, 132500m, 2));
            AddBids(monitorsAuction, (cairoHub, 150000m, 30), (delta, 155000m, 12), (smartEquip, 160000m, 5));
            AddBids(ciscoAuction, (cairoHub, 45000m, 10));

            db.SaveChanges();
        }

        private static void Rfqs(AssetXDbContext db)
        {
            var companies = db.Companies.ToDictionary(c => c.Email);
            var categories = db.Categories.ToDictionary(c => c.Name);
            if (!companies.TryGetValue("procurement@cairohub.test", out var cairoHub)
                || !companies.TryGetValue("info@deltasystems.test", out var delta)
                || !companies.TryGetValue("sales@niletech.test", out var nileTech)
                || !companies.TryGetValue("hello@cairodevices.test", out var cairoDevices)
                || !companies.TryGetValue("team@smartequip.test", out var smartEquip)
                || !categories.TryGetValue("Computers", out var computers)
                || !categories.TryGetValue("Networking", out var networking)
                || !categories.TryGetValue("Printers", out var printers))
                return;

            var now = DateTime.Now;

            Rfq NewRfq(Company buyer, Category category, string title, string description, int quantity, int deadlineDays, int daysAgo)
            {
                var rfq = new Rfq
                {
                    BuyerCompany = buyer,
                    Category = category,
                    Title = title,
                    Description = description,
                    Quantity = quantity,
                    Deadline = now.Date.AddDays(deadlineDays + 1).AddMinutes(-1),
                    Status = RfqStatus.Open,
                    CreatedDate = now.AddDays(-daysAgo)
                };
                db.Rfqs.Add(rfq);
                return rfq;
            }

            void AddOffer(Rfq rfq, Company seller, decimal price, int quantity, string terms, double hoursAgo)
            {
                db.Offers.Add(new Offer
                {
                    Rfq = rfq,
                    SellerCompany = seller,
                    Price = price,
                    Quantity = quantity,
                    Terms = terms,
                    ValidUntil = rfq.Deadline.Date.AddDays(14),
                    Status = OfferStatus.Submitted,
                    CreatedDate = now.AddHours(-hoursAgo)
                });
            }

            var laptops = NewRfq(cairoHub, computers, "Business laptops for training lab",
                "We need 25 business laptops for our training lab. Intel Core i5 10th gen or newer, 16 GB RAM and a 512 GB SSD. Refurbished or used in good condition is fine. Delivery to Maadi, Cairo.",
                25, 9, 3);
            AddOffer(laptops, nileTech, 437500m, 25, "Refurbished Dell Latitude 5410, Core i5 10th gen, 16 GB / 512 GB. 90-day warranty. Delivery in 7 days.", 60);
            AddOffer(laptops, delta, 468750m, 25, "Lenovo ThinkPad T14 Gen 1, good condition, 16 GB / 512 GB. Delivery in 5 days.", 40);
            AddOffer(laptops, cairoDevices, 412500m, 25, "HP EliteBook 840 G7, used in good condition, 16 GB / 512 GB. Delivery in 10 days.", 20);
            AddOffer(laptops, smartEquip, 450000m, 25, "Refurbished Dell Latitude 7410, 16 GB / 512 GB. Delivery in 12 days from Alexandria.", 6);

            var switches = NewRfq(delta, networking, "24-port PoE switches for branch offices",
                "Looking for 6 managed 24-port PoE+ gigabit switches with 10G uplinks for branch offices in Tanta and Mansoura. Cisco or HPE preferred.",
                6, 5, 2);
            AddOffer(switches, nileTech, 96000m, 6, "Cisco Catalyst 2960-X 24PS, used in good condition, tested. Delivery in 4 days.", 18);

            NewRfq(nileTech, printers, "Thermal label printers for warehouse",
                "We need 10 thermal label printers for shipping labels, 4-inch print width, USB and Ethernet. Zebra or similar.",
                10, 12, 1);

            db.SaveChanges();
        }
    }
}
