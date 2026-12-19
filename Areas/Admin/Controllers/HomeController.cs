using Darna.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Darna.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            ViewBag.UsersCount = _context.Users.Count();
            ViewBag.PendingListings = _context.Properties.Count(p => p.ModerationStatus == "Pending");
            ViewBag.OpenReports = _context.Reports.Count(r => !r.IsTreated);
            return View();
        }
    }
}
