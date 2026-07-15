using System.ComponentModel.DataAnnotations;

namespace DuKyWeb.Models
{
    // ─── Checkout ────────────────────────────────────────────────────────────────
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ")]
        [MaxLength(500)]
        public string Address { get; set; } = string.Empty;

        public List<CartItem> CartItems { get; set; } = new();
        public decimal Total { get; set; }

        public string? VoucherCode { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal FinalTotal => Total - DiscountAmount;
    }

    // ─── Admin Dashboard ─────────────────────────────────────────────────────────
    public class DashboardViewModel
    {
        public int TotalProducts { get; set; }
        public int TotalOrders { get; set; }
        public int TotalUsers { get; set; }
        public int TotalFeedbacks { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<Order> RecentOrders { get; set; } = new();

        // ─── Revenue chart (theo tháng) ───────────────────────────────────
        public int SelectedYear { get; set; }
        public List<int> AvailableYears { get; set; } = new();
        public List<decimal> MonthlyRevenue { get; set; } = new(); // 12 phần tử, tháng 1 → 12
    }

    // ─── Register ────────────────────────────────────────────────────────────────
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [MaxLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [MinLength(3, ErrorMessage = "Mật khẩu ít nhất 3 ký tự")]
        public string Password { get; set; } = string.Empty;
    }

    // ─── Login ───────────────────────────────────────────────────────────────────
    public class LoginViewModel
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }
}
