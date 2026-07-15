using System.ComponentModel.DataAnnotations;

namespace DuKyWeb.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Username { get; set; } = string.Empty;

        [Required, MaxLength(256)]
        public string Password { get; set; } = string.Empty; // stored as BCrypt hash

        [MaxLength(20)]
        public string Role { get; set; } = "customer"; // "admin" | "customer"

        // Navigation
        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
