using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DuKyWeb.Models
{
    public class ForumComment
    {
        public int Id { get; set; }

        public int PostId { get; set; }

        public int UserId { get; set; }

        public int? ParentCommentId { get; set; }

        [Required, MaxLength(1000)]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation
        [ForeignKey("PostId")]
        public ForumPost? Post { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [ForeignKey("ParentCommentId")]
        public ForumComment? ParentComment { get; set; }

        public ICollection<ForumComment> Replies { get; set; } = new List<ForumComment>();
    }
}
