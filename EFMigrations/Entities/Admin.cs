namespace EFMigrations.Entities
{
    public class Admin
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;

        public string? VerificationToken { get; set; }
        public DateTime? TokenExpiry { get; set; }

        public ICollection<AdminActionLog> ActionLogs { get; set; } = new List<AdminActionLog>();
    }
}
