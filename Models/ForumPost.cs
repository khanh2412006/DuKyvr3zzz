using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DuKyWeb.Models
{
    public class ForumPost
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        [Required, MaxLength(300)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        public bool IsPinned { get; set; } = false;

        public bool IsLocked { get; set; } = false;

        // Navigation
        [ForeignKey("UserId")]
        public User? User { get; set; }

        public ICollection<ForumComment> Comments { get; set; } = new List<ForumComment>();

        public ICollection<ForumLike> Likes { get; set; } = new List<ForumLike>();
    }
}
