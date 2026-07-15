using Microsoft.EntityFrameworkCore;
using DuKyWeb.Models;

namespace DuKyWeb.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Product>     Products     { get; set; }
        public DbSet<Article>     Articles     { get; set; }
        public DbSet<User>        Users        { get; set; }
        public DbSet<Order>       Orders       { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<Staff>       Staff        { get; set; }
        public DbSet<Feedback>    Feedbacks    { get; set; }
        public DbSet<ProductReview> ProductReviews { get; set; }
        public DbSet<ForumPost>    ForumPosts    { get; set; }
        public DbSet<ForumComment> ForumComments { get; set; }
        public DbSet<ForumLike>    ForumLikes    { get; set; }
        public DbSet<Voucher>      Vouchers      { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ── Indexes ────────────────────────────────────────────────────────
            builder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            // ── Relationships ──────────────────────────────────────────────────
            builder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<OrderDetail>()
                .HasOne(od => od.Order)
                .WithMany(o => o.OrderDetails)
                .HasForeignKey(od => od.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<OrderDetail>()
                .HasOne(od => od.Product)
                .WithMany(p => p.OrderDetails)
                .HasForeignKey(od => od.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProductReview>()
                .HasOne(r => r.Product)
                .WithMany()
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ProductReview>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ProductReview>()
                .HasIndex(r => new { r.ProductId, r.UserId })
                .IsUnique();

            builder.Entity<ForumPost>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ForumComment>()
                .HasOne(c => c.Post)
                .WithMany(p => p.Comments)
                .HasForeignKey(c => c.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ForumComment>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ForumComment>()
                .HasOne(c => c.ParentComment)
                .WithMany(c => c.Replies)
                .HasForeignKey(c => c.ParentCommentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ForumLike>()
                .HasOne(l => l.Post)
                .WithMany(p => p.Likes)
                .HasForeignKey(l => l.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ForumLike>()
                .HasOne(l => l.User)
                .WithMany()
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ForumLike>()
                .HasIndex(l => new { l.PostId, l.UserId })
                .IsUnique();

            builder.Entity<Voucher>()
                .HasIndex(v => v.Code)
                .IsUnique();

            builder.Entity<Order>()
                .HasOne(o => o.Voucher)
                .WithMany()
                .HasForeignKey(o => o.VoucherId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Feedback>()
                .HasOne(f => f.User)
                .WithMany()
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // ── Seed Data ──────────────────────────────────────────────────────
            // Admin account (password: 123 — BCrypt hashed below)
            builder.Entity<User>().HasData(new User
            {
                Id       = 1,
                Username = "admin",
                Password = "123",
                Role     = "admin"
            });

            builder.Entity<Staff>().HasData(
                new Staff { Id = 101, Name = "Nguyễn Văn A", Phone = "0987654321", Shift = "08:00 - 17:00", Position = "Quản lý",  Salary = 15000000 },
                new Staff { Id = 102, Name = "Trần Thị B",   Phone = "0123456789", Shift = "13:00 - 22:00", Position = "Pha chế",  Salary = 8000000  }
            );
        }
    }
}
