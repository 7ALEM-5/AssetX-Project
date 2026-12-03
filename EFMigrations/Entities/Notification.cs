namespace EFMigrations.Entities
{
    public class Notification
    {
        public int Id { get; set; }
        public string Type { get; set; } = null!;
        public string Message { get; set; } = null!;
        public bool IsRead { get; set; }
        public DateTime CreatedDate { get; set; }

        public int CompanyId { get; set; }
        public Company Company { get; set; } = null!;
    }
}
