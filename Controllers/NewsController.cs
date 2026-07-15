using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DuKyWeb.Data;

namespace DuKyWeb.Controllers
{
    public class NewsController : BaseController
    {
        private readonly ApplicationDbContext _db;
        public NewsController(ApplicationDbContext db) => _db = db;

        // GET /News
        public async Task<IActionResult> Index()
        {
            var articles = await _db.Articles.OrderByDescending(a => a.CreatedAt).ToListAsync();
            return View(articles);
        }

        // GET /News/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var article = await _db.Articles.FindAsync(id);
            if (article == null) return NotFound();
            return View(article);
        }
    }
}
