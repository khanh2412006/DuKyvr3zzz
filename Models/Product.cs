using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DuKyWeb.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,0)")]
        public decimal Price { get; set; }

        [MaxLength(50)]
        public string Type { get; set; } = string.Empty; // "Đồ ăn" | "Đồ uống"

        [MaxLength(500)]
        public string? Image { get; set; }

        public bool Featured { get; set; } = false;

        public string? Description { get; set; }

        public int Stock { get; set; } = 0;

        [NotMapped]
        public bool IsInStock => Stock > 0;

        // Navigation
        public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
    }
}
