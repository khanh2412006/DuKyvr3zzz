using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DuKyWeb.Data;
using DuKyWeb.Models;

namespace DuKyWeb.Controllers
{
    public class CartController : BaseController
    {
        private readonly ApplicationDbContext _db;
        public CartController(ApplicationDbContext db) => _db = db;

        // GET /Cart
        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        // POST /Cart/Add
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, string? returnUrl)
        {
            var product = await _db.Products.FindAsync(productId);
            if (product == null) return NotFound();

            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);

            if (item != null)
                item.Quantity++;
            else
                cart.Add(new CartItem
                {
                    ProductId = product.Id,
                    Name      = product.Name,
                    Price     = product.Price,
                    Image     = product.Image,
                    Quantity  = 1
                });

            SaveCart(cart);
            TempData["Success"] = $"Đã thêm \"{product.Name}\" vào giỏ hàng!";
            return Redirect(returnUrl ?? "/Products");
        }

        // POST /Cart/Update
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Update(int productId, int delta)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(c => c.ProductId == productId);

            if (item != null)
            {
                item.Quantity += delta;
                if (item.Quantity <= 0) cart.Remove(item);
            }

            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        // POST /Cart/Remove
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            var cart = GetCart();
            cart.RemoveAll(c => c.ProductId == productId);
            SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        // POST /Cart/ApplyVoucher
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyVoucher(string voucherCode)
        {
            if (CurrentUser == null) return RequireLogin();

            var cart = GetCart();
            var total = cart.Sum(c => c.Subtotal);

            var (voucher, error) = await ValidateVoucherAsync(voucherCode, total);
            if (voucher == null)
            {
                TempData["Error"] = error;
                return RedirectToAction(nameof(Checkout));
            }

            SetAppliedVoucherCode(voucher.Code);
            TempData["Success"] = "Áp dụng mã giảm giá thành công!";
            return RedirectToAction(nameof(Checkout));
        }

        // POST /Cart/RemoveVoucher
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult RemoveVoucher()
        {
            SetAppliedVoucherCode(null);
            return RedirectToAction(nameof(Checkout));
        }

        // Kiểm tra mã giảm giá: tồn tại, còn hạn, đang hoạt động, đủ điều kiện đơn hàng tối thiểu
        private async Task<(Voucher? voucher, string? error)> ValidateVoucherAsync(string? code, decimal orderTotal)
        {
            if (string.IsNullOrWhiteSpace(code))
                return (null, "Vui lòng nhập mã giảm giá.");

            var voucher = await _db.Vouchers.FirstOrDefaultAsync(v => v.Code == code.Trim());
            if (voucher == null)
                return (null, "Mã giảm giá không tồn tại.");

            if (!voucher.IsActive)
                return (null, "Mã giảm giá hiện không hoạt động.");

            if (DateTime.Now < voucher.StartDate || DateTime.Now > voucher.EndDate)
                return (null, "Mã giảm giá đã hết hạn hoặc chưa bắt đầu.");

            if (orderTotal < voucher.MinOrderValue)
                return (null, $"Đơn hàng cần tối thiểu {voucher.MinOrderValue.ToString("N0")} ₫ để áp dụng mã này.");

            var usedCount = await _db.Orders.CountAsync(o => o.VoucherId == voucher.Id);
            if (usedCount >= voucher.UsageLimit)
                return (null, "Mã giảm giá đã hết lượt sử dụng.");

            return (voucher, null);
        }

        private decimal CalculateDiscount(Voucher voucher, decimal orderTotal)
        {
            var discount = voucher.DiscountType == "Percent"
                ? orderTotal * voucher.DiscountValue / 100
                : voucher.DiscountValue;
            return Math.Min(discount, orderTotal);
        }

        // GET /Cart/Checkout
        public async Task<IActionResult> Checkout()
        {
            if (CurrentUser == null) return RequireLogin();
            var cart = GetCart();
            if (!cart.Any())
            {
                TempData["Error"] = "Giỏ hàng đang trống!";
                return RedirectToAction(nameof(Index));
            }

            var total = cart.Sum(c => c.Subtotal);
            var vm = new CheckoutViewModel
            {
                CartItems = cart,
                Total     = total
            };

            var voucherCode = GetAppliedVoucherCode();
            if (!string.IsNullOrWhiteSpace(voucherCode))
            {
                var (voucher, error) = await ValidateVoucherAsync(voucherCode, total);
                if (voucher != null)
                {
                    vm.VoucherCode     = voucher.Code;
                    vm.DiscountAmount  = CalculateDiscount(voucher, total);
                }
                else
                {
                    SetAppliedVoucherCode(null); // mã không còn hợp lệ, gỡ khỏi session
                }
            }

            return View(vm);
        }

        // POST /Cart/Checkout
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            if (CurrentUser == null) return RequireLogin();

            var cart = GetCart();
            model.CartItems = cart;
            model.Total     = cart.Sum(c => c.Subtotal);

            ModelState.Remove(nameof(CheckoutViewModel.VoucherCode));
            if (!ModelState.IsValid) return View(model);
            if (!cart.Any())
            {
                TempData["Error"] = "Giỏ hàng đang trống!";
                return RedirectToAction(nameof(Index));
            }

            Voucher? appliedVoucher = null;
            decimal discountAmount = 0;
            var voucherCode = GetAppliedVoucherCode();
            if (!string.IsNullOrWhiteSpace(voucherCode))
            {
                var (voucher, error) = await ValidateVoucherAsync(voucherCode, model.Total);
                if (voucher == null)
                {
                    TempData["Error"] = error + " Vui lòng thử lại.";
                    SetAppliedVoucherCode(null);
                    model.VoucherCode = null;
                    return View(model);
                }
                appliedVoucher = voucher;
                discountAmount = CalculateDiscount(voucher, model.Total);
            }

            var order = new Order
            {
                UserId         = CurrentUser.Id,
                Name           = model.Name,
                Phone          = model.Phone,
                Address        = model.Address,
                Date           = DateTime.Now,
                Status         = "Chờ xác nhận",
                Total          = model.Total - discountAmount,
                VoucherId      = appliedVoucher?.Id,
                DiscountAmount = discountAmount,
                OrderDetails = cart.Select(c => new OrderDetail
                {
                    ProductId = c.ProductId,
                    Quantity  = c.Quantity,
                    Price     = c.Price
                }).ToList()
            };

            _db.Orders.Add(order);
            await _db.SaveChangesAsync();

            SaveCart(new List<CartItem>()); // clear cart
            SetAppliedVoucherCode(null);     // clear voucher, chỉ áp dụng 1 lần / đơn hàng
            TempData["Success"] = "Đặt hàng thành công! Cảm ơn bạn đã mua sắm tại Du ký.";
            return RedirectToAction("Index", "Orders");
        }
    }
}
