using System.Security.Claims;
using EFMigrations.Contexts;
using EFMigrations.Entities;

namespace AssetX_MVC.Services
{
    public static class AdminActions
    {
        public const string ApproveCompany = "ApproveCompany";
        public const string RejectCompany = "RejectCompany";
        public const string RequestCompanyInfo = "RequestCompanyInfo";
        public const string SuspendCompany = "SuspendCompany";
        public const string ReinstateCompany = "ReinstateCompany";
        public const string ApproveListing = "ApproveListing";
        public const string RejectListing = "RejectListing";
        public const string ReviewDispute = "ReviewDispute";
        public const string ResolveDispute = "ResolveDispute";

        public static string Describe(string action) => action switch
        {
            ApproveCompany => "Approved company",
            RejectCompany => "Rejected company",
            RequestCompanyInfo => "Asked company for more info",
            SuspendCompany => "Suspended company",
            ReinstateCompany => "Reinstated company",
            ApproveListing => "Approved listing",
            RejectListing => "Rejected listing",
            ReviewDispute => "Started dispute review",
            ResolveDispute => "Resolved dispute",
            _ => action
        };
    }

    public class AdminAudit
    {
        public const string AdminRole = "Admin";

        private readonly IHttpContextAccessor _http;
        private readonly AssetXDbContext _db;

        public AdminAudit(IHttpContextAccessor http, AssetXDbContext db)
        {
            _http = http;
            _db = db;
        }

        public int? AdminId
        {
            get
            {
                var user = _http.HttpContext?.User;
                if (user?.Identity?.IsAuthenticated != true || !user.IsInRole(AdminRole)) return null;
                return int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
            }
        }

        public void Log(string action, string targetType, int targetId, string? reason = null)
        {
            var adminId = AdminId ?? throw new InvalidOperationException("No admin is signed in.");
            _db.AdminActionLogs.Add(new AdminActionLog
            {
                AdminId = adminId,
                ActionType = action,
                TargetType = targetType,
                TargetId = targetId,
                Reason = reason == null ? null : reason.Length > 1000 ? reason[..1000] : reason,
                CreatedDate = DateTime.Now
            });
        }
    }
}
