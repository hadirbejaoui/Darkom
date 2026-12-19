using Darna.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darna.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ListingsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ListingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Liste des annonces en attente
        public async Task<IActionResult> Index()
        {
            var pending = await _context.Properties
                .Where(p => p.ModerationStatus == "Pending" && !p.IsDeleted)
                .ToListAsync();
            return View(pending);
        }

        [HttpPost]
        public async Task<IActionResult> Approve(int id)
        {
            var property = await _context.Properties.FindAsync(id);
            if (property != null)
            {
                property.ModerationStatus = "Approved";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Reject(int id)
        {
            var property = await _context.Properties.FindAsync(id);
            if (property != null)
            {
                property.ModerationStatus = "Rejected";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }
    }
}
