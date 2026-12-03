namespace EFMigrations.Entities
{
    public class AdminActionLog
    {
        public int Id { get; set; }
        public string ActionType { get; set; } = null!;
        public string TargetType { get; set; } = null!;
        public int TargetId { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedDate { get; set; }

        public int AdminId { get; set; }
        public Admin Admin { get; set; } = null!;
    }
}
