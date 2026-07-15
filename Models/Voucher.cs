using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DuKyWeb.Models
{
    public class Voucher
    {
        public int Id { get; set; }

        [Required, MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(20)]
        public string DiscountType { get; set; } = "Percent"; // "Percent" | "Amount"

        [Column(TypeName = "decimal(18,0)")]
        public decimal DiscountValue { get; set; }

        [Column(TypeName = "decimal(18,0)")]
        public decimal MinOrderValue { get; set; }

        public DateTime StartDate { get; set; } = DateTime.Now;

        public DateTime EndDate { get; set; } = DateTime.Now.AddDays(30);

        public int UsageLimit { get; set; } = 100;

        public bool IsActive { get; set; } = true;

        [NotMapped]
        public bool IsCurrentlyValid => IsActive && DateTime.Now >= StartDate && DateTime.Now <= EndDate;
    }
}
