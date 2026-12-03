namespace EFMigrations.Entities
{
    public class ListingImage
    {
        public int Id { get; set; }
        public string ImagePath { get; set; } = null!;

        public int ListingId { get; set; }
        public Listing Listing { get; set; } = null!;
    }
}
