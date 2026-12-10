using AssetX_MVC.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AssetX_MVC.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = AdminAudit.AdminRole)]
    public abstract class AdminController : Controller
    {
    }
}
