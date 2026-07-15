using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using DuKyWeb.Extensions;
using DuKyWeb.Models;

namespace DuKyWeb.Controllers
{
    public class BaseController : Controller
    {
        // ── Session keys ──────────────────────────────────────────────────────
        protected const string SessionUser = "CurrentUser";
        protected const string SessionCart = "Cart";
        protected const string SessionVoucher = "VoucherCode";

        // ── Helpers ───────────────────────────────────────────────────────────
        protected User? CurrentUser => HttpContext.Session.GetObject<User>(SessionUser);

        protected List<CartItem> GetCart()
            => HttpContext.Session.GetObject<List<CartItem>>(SessionCart) ?? new List<CartItem>();

        protected void SaveCart(List<CartItem> cart)
            => HttpContext.Session.SetObject(SessionCart, cart);

        protected int CartCount()
            => GetCart().Sum(c => c.Quantity);

        protected string? GetAppliedVoucherCode()
            => HttpContext.Session.GetString(SessionVoucher);

        protected void SetAppliedVoucherCode(string? code)
        {
            if (string.IsNullOrWhiteSpace(code))
                HttpContext.Session.Remove(SessionVoucher);
            else
                HttpContext.Session.SetString(SessionVoucher, code);
        }

        // ── Pass shared data to all views ─────────────────────────────────────
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            base.OnActionExecuting(context);
            ViewBag.CurrentUser = CurrentUser;
            ViewBag.CartCount   = CartCount();
        }

        // ── Auth guards ───────────────────────────────────────────────────────
        protected IActionResult RequireLogin()
        {
            TempData["Error"] = "Vui lòng đăng nhập để tiếp tục.";
            return RedirectToAction("Login", "Account");
        }

        protected IActionResult RequireAdmin()
        {
            TempData["Error"] = "Bạn không có quyền truy cập trang này.";
            return RedirectToAction("Index", "Home");
        }
    }
}
