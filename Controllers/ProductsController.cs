using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DuKyWeb.Data;
using DuKyWeb.Models;

namespace DuKyWeb.Controllers
{
    public class ProductsController : BaseController
    {
        private readonly ApplicationDbContext _db;
        public ProductsController(ApplicationDbContext db) => _db = db;

        // GET /Products?search=&type=
        public async Task<IActionResult> Index(string? search, string? type)
        {
            var query = _db.Products.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p => p.Name.Contains(search));

            if (!string.IsNullOrWhiteSpace(type) && type != "All")
                query = query.Where(p => p.Type == type);

            var products = await query.ToListAsync();

            ViewBag.Search     = search;
            ViewBag.FilterType = type ?? "All";
            ViewBag.Total      = products.Count;
            return View(products);
        }

        // GET /Products/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null) return NotFound();

            var related = await _db.Products
                .Where(p => p.Type == product.Type && p.Id != product.Id)
                .Take(4)
                .ToListAsync();

            var reviews = await _db.ProductReviews
                .Include(r => r.User)
                .Where(r => r.ProductId == id && !r.IsHidden)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            ViewBag.RelatedProducts = related;
            ViewBag.Reviews         = reviews;
            ViewBag.AverageRating   = reviews.Any() ? reviews.Average(r => r.Rating) : 0;
            ViewBag.ReviewCount     = reviews.Count;
            ViewBag.CanReview       = CurrentUser != null
                && !await _db.ProductReviews.AnyAsync(r => r.ProductId == id && r.UserId == CurrentUser.Id);

            return View(product);
        }

        // POST /Products/AddReview
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int productId, int rating, string comment)
        {
            if (CurrentUser == null) return RequireLogin();

            var product = await _db.Products.FindAsync(productId);
            if (product == null) return NotFound();

            if (rating < 1 || rating > 5 || string.IsNullOrWhiteSpace(comment))
            {
                TempData["Error"] = "Vui lòng chọn số sao và nhập nội dung đánh giá.";
                return RedirectToAction(nameof(Details), new { id = productId });
            }

            var already = await _db.ProductReviews
                .AnyAsync(r => r.ProductId == productId && r.UserId == CurrentUser.Id);
            if (already)
            {
                TempData["Error"] = "Bạn đã đánh giá sản phẩm này rồi.";
                return RedirectToAction(nameof(Details), new { id = productId });
            }

            _db.ProductReviews.Add(new ProductReview
            {
                ProductId = productId,
                UserId    = CurrentUser.Id,
                Rating    = rating,
                Comment   = comment.Trim(),
                CreatedAt = DateTime.Now
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = "Cảm ơn bạn đã đánh giá sản phẩm!";
            return RedirectToAction(nameof(Details), new { id = productId });
        }
    }
}
