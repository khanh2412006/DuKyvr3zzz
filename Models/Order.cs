using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DuKyWeb.Models
{
    public class Order
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Address { get; set; } = string.Empty;

        public DateTime Date { get; set; } = DateTime.Now;

        [MaxLength(50)]
        public string Status { get; set; } = "Chờ xác nhận";
        // "Chờ xác nhận" | "Đang giao hàng" | "Đã giao hàng" | "Đã huỷ"

        [Column(TypeName = "decimal(18,0)")]
        public decimal Total { get; set; }

        public int? VoucherId { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        public decimal DiscountAmount { get; set; } = 0;

        // Navigation
        [ForeignKey("UserId")]
        public User? User { get; set; }

        [ForeignKey("VoucherId")]
        public Voucher? Voucher { get; set; }

        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}
