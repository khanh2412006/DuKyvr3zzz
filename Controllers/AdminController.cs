using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DuKyWeb.Data;
using DuKyWeb.Models;

namespace DuKyWeb.Controllers
{
    public class AdminController : BaseController
    {
        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;

        public AdminController(ApplicationDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // ── Guard ─────────────────────────────────────────────────────────────
        private bool IsAdmin() => CurrentUser?.Role == "admin";

        // ── Upload helper ─────────────────────────────────────────────────────
        private async Task<string?> SaveImageAsync(IFormFile? imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
                return null;

            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
                return null;

            var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileName = Guid.NewGuid().ToString() + ext;
            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(stream);
            }

            return "/uploads/" + fileName;
        }

        // ═══════════════════════════════════════════════════════════════════════
        // DASHBOARD
        // ═══════════════════════════════════════════════════════════════════════
        public async Task<IActionResult> Index(int? year)
        {
            if (!IsAdmin()) return RequireAdmin();

            // Chỉ tính doanh thu từ các đơn đã hoàn tất (giống TotalRevenue hiện có)
            const string completedStatus = "Đã giao hàng";

            var completedOrders = _db.Orders.Where(o => o.Status == completedStatus);

            // Danh sách các năm có đơn hàng, mới nhất trước
            var availableYears = await _db.Orders
                .Select(o => o.Date.Year)
                .Distinct()
                .OrderByDescending(y => y)
                .ToListAsync();

            if (availableYears.Count == 0)
                availableYears.Add(DateTime.Now.Year);

            var selectedYear = (year.HasValue && availableYears.Contains(year.Value))
                ? year.Value
                : availableYears[0];

            // Doanh thu theo từng tháng (1 → 12) của năm được chọn
            var revenueByMonth = await completedOrders
                .Where(o => o.Date.Year == selectedYear)
                .GroupBy(o => o.Date.Month)
                .Select(g => new { Month = g.Key, Revenue = g.Sum(o => o.Total) })
                .ToListAsync();

            var monthlyRevenue = Enumerable.Range(1, 12)
                .Select(m => revenueByMonth.FirstOrDefault(x => x.Month == m)?.Revenue ?? 0m)
                .ToList();

            var vm = new DashboardViewModel
            {
                TotalProducts  = await _db.Products.CountAsync(),
                TotalOrders    = await _db.Orders.CountAsync(),
                TotalUsers     = await _db.Users.CountAsync(),
                TotalFeedbacks = await _db.Feedbacks.CountAsync(),
                TotalRevenue   = await completedOrders.SumAsync(o => o.Total),
                RecentOrders   = await _db.Orders
                    .Include(o => o.User)
                    .OrderByDescending(o => o.Date)
                    .Take(5)
                    .ToListAsync(),
                SelectedYear    = selectedYear,
                AvailableYears  = availableYears,
                MonthlyRevenue  = monthlyRevenue
            };
            return View(vm);
        }

        // ═══════════════════════════════════════════════════════════════════════
        // PRODUCTS
        // ═══════════════════════════════════════════════════════════════════════
        public async Task<IActionResult> Products()
        {
            if (!IsAdmin()) return RequireAdmin();
            return View(await _db.Products.ToListAsync());
        }

        public IActionResult CreateProduct()
        {
            if (!IsAdmin()) return RequireAdmin();
            return View(new Product());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateProduct(Product model, IFormFile? ImageFile)
        {
            if (!IsAdmin()) return RequireAdmin();

            // Xử lý upload ảnh trước khi validate
            if (ImageFile != null && ImageFile.Length > 0)
            {
                var savedPath = await SaveImageAsync(ImageFile);
                if (savedPath != null)
                    model.Image = savedPath;
            }

            // Bỏ validate ImageFile vì không phải field bắt buộc trong Model
            ModelState.Remove("ImageFile");

            if (!ModelState.IsValid) return View(model);

            _db.Products.Add(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã thêm sản phẩm thành công!";
            return RedirectToAction(nameof(Products));
        }

        public async Task<IActionResult> EditProduct(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var p = await _db.Products.FindAsync(id);
            if (p == null) return NotFound();
            return View(p);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProduct(Product model, IFormFile? ImageFile)
        {
            if (!IsAdmin()) return RequireAdmin();

            // Lấy ảnh cũ từ database
            var existingProduct = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == model.Id);
            string? oldImage = existingProduct?.Image;

            // Xử lý upload ảnh mới (nếu có)
            if (ImageFile != null && ImageFile.Length > 0)
            {
                var savedPath = await SaveImageAsync(ImageFile);
                if (savedPath != null)
                    model.Image = savedPath;
                else
                    model.Image = oldImage; // giữ ảnh cũ nếu upload thất bại
            }
            else
            {
                // Không chọn ảnh mới → giữ nguyên ảnh cũ
                model.Image = oldImage;
            }

            // Bỏ validate ImageFile
            ModelState.Remove("ImageFile");

            if (!ModelState.IsValid) return View(model);

            _db.Products.Update(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật sản phẩm!";
            return RedirectToAction(nameof(Products));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var p = await _db.Products.FindAsync(id);
            if (p != null) { _db.Products.Remove(p); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Đã xóa sản phẩm!";
            return RedirectToAction(nameof(Products));
        }

        // ═══════════════════════════════════════════════════════════════════════
        // ARTICLES (TIN TỨC)
        // ═══════════════════════════════════════════════════════════════════════
        public async Task<IActionResult> Articles()
        {
            if (!IsAdmin()) return RequireAdmin();
            return View(await _db.Articles.OrderByDescending(a => a.CreatedAt).ToListAsync());
        }

        public IActionResult CreateArticle()
        {
            if (!IsAdmin()) return RequireAdmin();
            return View(new Article());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateArticle(Article model, IFormFile? ImageFile)
        {
            if (!IsAdmin()) return RequireAdmin();

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var savedPath = await SaveImageAsync(ImageFile);
                if (savedPath != null) model.Image = savedPath;
            }

            ModelState.Remove("ImageFile");
            if (!ModelState.IsValid) return View(model);

            model.CreatedAt = DateTime.Now;
            _db.Articles.Add(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã thêm bài viết!";
            return RedirectToAction(nameof(Articles));
        }

        public async Task<IActionResult> EditArticle(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var a = await _db.Articles.FindAsync(id);
            if (a == null) return NotFound();
            return View(a);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditArticle(Article model, IFormFile? ImageFile)
        {
            if (!IsAdmin()) return RequireAdmin();

            var existing = await _db.Articles.AsNoTracking().FirstOrDefaultAsync(a => a.Id == model.Id);
            string? oldImage = existing?.Image;

            if (ImageFile != null && ImageFile.Length > 0)
            {
                var savedPath = await SaveImageAsync(ImageFile);
                model.Image = savedPath ?? oldImage;
            }
            else
            {
                model.Image = oldImage;
            }

            ModelState.Remove("ImageFile");
            if (!ModelState.IsValid) return View(model);

            _db.Articles.Update(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật bài viết!";
            return RedirectToAction(nameof(Articles));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteArticle(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var a = await _db.Articles.FindAsync(id);
            if (a != null) { _db.Articles.Remove(a); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Đã xóa bài viết!";
            return RedirectToAction(nameof(Articles));
        }

        // ═══════════════════════════════════════════════════════════════════════
        // STAFF (NHÂN VIÊN)
        // ═══════════════════════════════════════════════════════════════════════
        public async Task<IActionResult> Staff()
        {
            if (!IsAdmin()) return RequireAdmin();
            return View(await _db.Staff.ToListAsync());
        }

        public IActionResult CreateStaff()
        {
            if (!IsAdmin()) return RequireAdmin();
            return View(new Staff());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateStaff(Staff model)
        {
            if (!IsAdmin()) return RequireAdmin();
            if (!ModelState.IsValid) return View(model);

            _db.Staff.Add(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã thêm nhân viên!";
            return RedirectToAction(nameof(Staff));
        }

        public async Task<IActionResult> EditStaff(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var s = await _db.Staff.FindAsync(id);
            if (s == null) return NotFound();
            return View(s);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditStaff(Staff model)
        {
            if (!IsAdmin()) return RequireAdmin();
            if (!ModelState.IsValid) return View(model);

            _db.Staff.Update(model);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Đã cập nhật nhân viên!";
            return RedirectToAction(nameof(Staff));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteStaff(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var s = await _db.Staff.FindAsync(id);
            if (s != null) { _db.Staff.Remove(s); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Đã xóa nhân viên!";
            return RedirectToAction(nameof(Staff));
        }

        // ═══════════════════════════════════════════════════════════════════════
        // FEEDBACKS (PHẢN HỒI)
        // ═══════════════════════════════════════════════════════════════════════
        public async Task<IActionResult> Feedbacks()
        {
            if (!IsAdmin()) return RequireAdmin();
            return View(await _db.Feedbacks.OrderByDescending(f => f.Date).ToListAsync());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFeedback(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var f = await _db.Feedbacks.FindAsync(id);
            if (f != null) { _db.Feedbacks.Remove(f); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Đã xóa phản hồi!";
            return RedirectToAction(nameof(Feedbacks));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ReplyFeedback(int id, string adminReply)
        {
            if (!IsAdmin()) return RequireAdmin();

            var f = await _db.Feedbacks.FindAsync(id);
            if (f == null) return NotFound();

            if (string.IsNullOrWhiteSpace(adminReply))
            {
                TempData["Error"] = "Vui lòng nhập nội dung trả lời.";
                return RedirectToAction(nameof(Feedbacks));
            }

            f.AdminReply = adminReply.Trim();
            f.RepliedAt  = DateTime.Now;
            f.Status     = "Đã trả lời";
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã gửi trả lời cho khách hàng!";
            return RedirectToAction(nameof(Feedbacks));
        }

        // ═══════════════════════════════════════════════════════════════════════
        // USERS (NGƯỜI DÙNG)
        // ═══════════════════════════════════════════════════════════════════════
        public async Task<IActionResult> Users()
        {
            if (!IsAdmin()) return RequireAdmin();
            return View(await _db.Users.ToListAsync());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserRole(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var u = await _db.Users.FindAsync(id);
            if (u != null && u.Role != "admin") // protect admin account
            {
                u.Role = u.Role == "customer" ? "admin" : "customer";
                await _db.SaveChangesAsync();
            }
            TempData["Success"] = "Đã cập nhật quyền người dùng!";
            return RedirectToAction(nameof(Users));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUser(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var u = await _db.Users.FindAsync(id);
            if (u != null && u.Username != "admin")
            {
                _db.Users.Remove(u);
                await _db.SaveChangesAsync();
            }
            TempData["Success"] = "Đã xóa người dùng!";
            return RedirectToAction(nameof(Users));
        }

        // ═══════════════════════════════════════════════════════════════════════
        // PRODUCT REVIEWS (ĐÁNH GIÁ SẢN PHẨM)
        // ═══════════════════════════════════════════════════════════════════════
        public async Task<IActionResult> ProductReviews()
        {
            if (!IsAdmin()) return RequireAdmin();

            var reviews = await _db.ProductReviews
                .Include(r => r.Product)
                .Include(r => r.User)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reviews);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleReviewVisibility(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var r = await _db.ProductReviews.FindAsync(id);
            if (r != null)
            {
                r.IsHidden = !r.IsHidden;
                await _db.SaveChangesAsync();
            }
            TempData["Success"] = "Đã cập nhật trạng thái đánh giá!";
            return RedirectToAction(nameof(ProductReviews));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var r = await _db.ProductReviews.FindAsync(id);
            if (r != null) { _db.ProductReviews.Remove(r); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Đã xóa đánh giá!";
            return RedirectToAction(nameof(ProductReviews));
        }

        // ═══════════════════════════════════════════════════════════════════════
        // FORUM (DIỄN ĐÀN)
        // ═══════════════════════════════════════════════════════════════════════
        public async Task<IActionResult> ForumPosts()
        {
            if (!IsAdmin()) return RequireAdmin();

            var posts = await _db.ForumPosts
                .Include(p => p.User)
                .Include(p => p.Comments)
                .Include(p => p.Likes)
                .OrderByDescending(p => p.IsPinned)
                .ThenByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(posts);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePinPost(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var p = await _db.ForumPosts.FindAsync(id);
            if (p != null) { p.IsPinned = !p.IsPinned; await _db.SaveChangesAsync(); }
            TempData["Success"] = "Đã cập nhật trạng thái ghim!";
            return RedirectToAction(nameof(ForumPosts));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLockPost(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var p = await _db.ForumPosts.FindAsync(id);
            if (p != null) { p.IsLocked = !p.IsLocked; await _db.SaveChangesAsync(); }
            TempData["Success"] = "Đã cập nhật trạng thái khóa!";
            return RedirectToAction(nameof(ForumPosts));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteForumPost(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var p = await _db.ForumPosts.FindAsync(id);
            if (p != null) { _db.ForumPosts.Remove(p); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Đã xóa bài viết!";
            return RedirectToAction(nameof(ForumPosts));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteForumComment(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var c = await _db.ForumComments.FindAsync(id);
            if (c != null) { _db.ForumComments.Remove(c); await _db.SaveChangesAsync(); }
            TempData["Success"] = "Đã xóa bình luận!";
            return RedirectToAction(nameof(ForumPosts));
        }

        // ═══════════════════════════════════════════════════════════════════════
        // VOUCHERS (MÃ GIẢM GIÁ)
        // ═══════════════════════════════════════════════════════════════════════
        public async Task<IActionResult> Vouchers()
        {
            if (!IsAdmin()) return RequireAdmin();
            var vouchers = await _db.Vouchers.OrderByDescending(v => v.Id).ToListAsync();
            return View(vouchers);
        }

        public IActionResult CreateVoucher()
        {
            if (!IsAdmin()) return RequireAdmin();
            return View(new Voucher());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVoucher(Voucher model)
        {
            if (!IsAdmin()) return RequireAdmin();

            ModelState.Remove(nameof(Voucher.Id));
            if (!ModelState.IsValid) return View(model);

            model.Code = model.Code.Trim().ToUpper();

            var exists = await _db.Vouchers.AnyAsync(v => v.Code == model.Code);
            if (exists)
            {
                ModelState.AddModelError(nameof(Voucher.Code), "Mã giảm giá này đã tồn tại.");
                return View(model);
            }

            _db.Vouchers.Add(model);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã tạo mã giảm giá!";
            return RedirectToAction(nameof(Vouchers));
        }

        public async Task<IActionResult> EditVoucher(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var voucher = await _db.Vouchers.FindAsync(id);
            if (voucher == null) return NotFound();
            return View(voucher);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditVoucher(int id, Voucher model)
        {
            if (!IsAdmin()) return RequireAdmin();

            var voucher = await _db.Vouchers.FindAsync(id);
            if (voucher == null) return NotFound();

            ModelState.Remove(nameof(Voucher.Id));
            if (!ModelState.IsValid) return View(model);

            var newCode = model.Code.Trim().ToUpper();
            var codeTaken = await _db.Vouchers.AnyAsync(v => v.Code == newCode && v.Id != id);
            if (codeTaken)
            {
                ModelState.AddModelError(nameof(Voucher.Code), "Mã giảm giá này đã tồn tại.");
                return View(model);
            }

            voucher.Code          = newCode;
            voucher.DiscountType  = model.DiscountType;
            voucher.DiscountValue = model.DiscountValue;
            voucher.MinOrderValue = model.MinOrderValue;
            voucher.StartDate     = model.StartDate;
            voucher.EndDate       = model.EndDate;
            voucher.UsageLimit    = model.UsageLimit;
            voucher.IsActive      = model.IsActive;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã cập nhật mã giảm giá!";
            return RedirectToAction(nameof(Vouchers));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleVoucher(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var v = await _db.Vouchers.FindAsync(id);
            if (v != null) { v.IsActive = !v.IsActive; await _db.SaveChangesAsync(); }
            TempData["Success"] = "Đã cập nhật trạng thái mã giảm giá!";
            return RedirectToAction(nameof(Vouchers));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteVoucher(int id)
        {
            if (!IsAdmin()) return RequireAdmin();
            var v = await _db.Vouchers.FindAsync(id);
            if (v != null)
            {
                var used = await _db.Orders.AnyAsync(o => o.VoucherId == id);
                if (used)
                {
                    TempData["Error"] = "Không thể xóa mã đã được sử dụng trong đơn hàng. Bạn có thể tắt (Bật/Tắt) thay vì xóa.";
                    return RedirectToAction(nameof(Vouchers));
                }
                _db.Vouchers.Remove(v);
                await _db.SaveChangesAsync();
            }
            TempData["Success"] = "Đã xóa mã giảm giá!";
            return RedirectToAction(nameof(Vouchers));
        }

        // ═══════════════════════════════════════════════════════════════════════
        // ORDERS (ĐƠN HÀNG)
        // ═══════════════════════════════════════════════════════════════════════
        public async Task<IActionResult> Orders()
        {
            if (!IsAdmin()) return RequireAdmin();

            var orders = await _db.Orders
                .Include(o => o.User)
                .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
                .OrderByDescending(o => o.Date)
                .ToListAsync();

            return View(orders);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int id, string status)
        {
            if (!IsAdmin()) return RequireAdmin();
            var o = await _db.Orders.FindAsync(id);
            if (o != null)
            {
                o.Status = status;
                await _db.SaveChangesAsync();
            }
            TempData["Success"] = "Đã cập nhật trạng thái đơn hàng!";
            return RedirectToAction(nameof(Orders));
        }
    }
}
