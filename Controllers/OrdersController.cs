using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DuKyWeb.Data;

namespace DuKyWeb.Controllers
{
    public class OrdersController : BaseController
    {
        private readonly ApplicationDbContext _db;
        public OrdersController(ApplicationDbContext db) => _db = db;

        // GET /Orders
        public async Task<IActionResult> Index()
        {
            if (CurrentUser == null) return RequireLogin();

            var orders = await _db.Orders
                .Where(o => o.UserId == CurrentUser.Id)
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .OrderByDescending(o => o.Date)
                .ToListAsync();

            return View(orders);
        }
    }
}
