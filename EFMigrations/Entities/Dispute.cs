using EFMigrations.Enums;

namespace EFMigrations.Entities
{
    public class Dispute
    {
        public int Id { get; set; }
        public string Reason { get; set; } = null!;
        public DisputeStatus Status { get; set; }
        public string? Resolution { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? ResolvedDate { get; set; }

        public int TransactionId { get; set; }
        public Transaction Transaction { get; set; } = null!;

        public int FiledByCompanyId { get; set; }
        public Company FiledByCompany { get; set; } = null!;

        public int? HandledByAdminId { get; set; }
        public Admin? HandledByAdmin { get; set; }
    }
}
