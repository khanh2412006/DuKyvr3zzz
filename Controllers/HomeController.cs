using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DuKyWeb.Data;

namespace DuKyWeb.Controllers
{
    public class HomeController : BaseController
    {
        private readonly ApplicationDbContext _db;
        public HomeController(ApplicationDbContext db) => _db = db;

        // GET /
        public async Task<IActionResult> Index()
        {
            var featured = await _db.Products
                .Where(p => p.Featured)
                .Take(8)
                .ToListAsync();

            return View(featured);
        }

        public IActionResult Error() => View();
    }
}
