using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DuKyWeb.Models
{
    public class Feedback
    {
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public DateTime Date { get; set; } = DateTime.Now;

        public int? UserId { get; set; }

        public string? AdminReply { get; set; }

        public DateTime? RepliedAt { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Chưa xử lý"; // "Chưa xử lý" | "Đã trả lời"

        // Navigation
        [ForeignKey("UserId")]
        public User? User { get; set; }
    }
}
