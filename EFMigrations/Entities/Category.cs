namespace EFMigrations.Entities
{
    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;

        public ICollection<Listing> Listings { get; set; } = new List<Listing>();
        public ICollection<Rfq> Rfqs { get; set; } = new List<Rfq>();
    }
}
