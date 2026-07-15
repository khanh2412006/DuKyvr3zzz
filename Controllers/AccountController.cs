using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DuKyWeb.Data;
using DuKyWeb.Extensions;
using DuKyWeb.Models;

namespace DuKyWeb.Controllers
{
    public class AccountController : BaseController
    {
        private readonly ApplicationDbContext _db;
        public AccountController(ApplicationDbContext db) => _db = db;

        // GET /Account/Login
        public IActionResult Login() => CurrentUser != null
            ? RedirectToAction("Index", "Home")
            : View();

        // POST /Account/Login
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == model.Username);
            if (user == null || user.Password != model.Password)
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng!");
                return View(model);
            }

            HttpContext.Session.SetObject(SessionUser, user);

            return user.Role == "admin"
                ? RedirectToAction("Index", "Admin")
                : RedirectToAction("Index", "Home");
        }

        // GET /Account/Register
        public IActionResult Register() => CurrentUser != null
            ? RedirectToAction("Index", "Home")
            : View();

        // POST /Account/Register
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (await _db.Users.AnyAsync(u => u.Username == model.Username))
            {
                ModelState.AddModelError("Username", "Tên đăng nhập đã được sử dụng!");
                return View(model);
            }

            var user = new User
            {
                Username = model.Username,
                Password = model.Password,
                Role     = "customer"
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction(nameof(Login));
        }

        // POST /Account/Logout
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}
