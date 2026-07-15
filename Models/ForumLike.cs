using System.ComponentModel.DataAnnotations.Schema;

namespace DuKyWeb.Models
{
    public class ForumLike
    {
        public int Id { get; set; }

        public int PostId { get; set; }

        public int UserId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        [ForeignKey("PostId")]
        public ForumPost? Post { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }
    }
}
