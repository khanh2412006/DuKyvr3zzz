using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DuKyWeb.Data;
using DuKyWeb.Models;

namespace DuKyWeb.Controllers
{
    public class ForumController : BaseController
    {
        private readonly ApplicationDbContext _db;
        public ForumController(ApplicationDbContext db) => _db = db;

        // GET /Forum
        public async Task<IActionResult> Index()
        {
            var posts = await _db.ForumPosts
                .Include(p => p.User)
                .Include(p => p.Comments)
                .Include(p => p.Likes)
                .OrderByDescending(p => p.IsPinned)
                .ThenByDescending(p => p.CreatedAt)
                .ToListAsync();

            return View(posts);
        }

        // GET /Forum/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var post = await _db.ForumPosts
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Comments).ThenInclude(c => c.User)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (post == null) return NotFound();

            ViewBag.HasLiked = CurrentUser != null && post.Likes.Any(l => l.UserId == CurrentUser.Id);
            return View(post);
        }

        // GET /Forum/Create
        public IActionResult Create()
        {
            if (CurrentUser == null) return RequireLogin();
            return View(new ForumPost());
        }

        // POST /Forum/Create
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ForumPost model)
        {
            if (CurrentUser == null) return RequireLogin();

            ModelState.Remove(nameof(ForumPost.UserId));
            if (!ModelState.IsValid) return View(model);

            var post = new ForumPost
            {
                UserId    = CurrentUser.Id,
                Title     = model.Title,
                Content   = model.Content,
                CreatedAt = DateTime.Now
            };

            _db.ForumPosts.Add(post);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã đăng bài viết!";
            return RedirectToAction(nameof(Details), new { id = post.Id });
        }

        // GET /Forum/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            if (CurrentUser == null) return RequireLogin();

            var post = await _db.ForumPosts.FindAsync(id);
            if (post == null) return NotFound();
            if (post.UserId != CurrentUser.Id)
            {
                TempData["Error"] = "Bạn chỉ có thể sửa bài viết của mình.";
                return RedirectToAction(nameof(Details), new { id });
            }

            return View(post);
        }

        // POST /Forum/Edit/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ForumPost model)
        {
            if (CurrentUser == null) return RequireLogin();

            var post = await _db.ForumPosts.FindAsync(id);
            if (post == null) return NotFound();
            if (post.UserId != CurrentUser.Id)
            {
                TempData["Error"] = "Bạn chỉ có thể sửa bài viết của mình.";
                return RedirectToAction(nameof(Details), new { id });
            }
            if (post.IsLocked)
            {
                TempData["Error"] = "Bài viết đã bị khóa, không thể chỉnh sửa.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (string.IsNullOrWhiteSpace(model.Title) || string.IsNullOrWhiteSpace(model.Content))
            {
                TempData["Error"] = "Vui lòng nhập đầy đủ tiêu đề và nội dung.";
                return View(post);
            }

            post.Title     = model.Title;
            post.Content   = model.Content;
            post.UpdatedAt = DateTime.Now;
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã cập nhật bài viết!";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST /Forum/Delete/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            if (CurrentUser == null) return RequireLogin();

            var post = await _db.ForumPosts.FindAsync(id);
            if (post == null) return NotFound();
            if (post.UserId != CurrentUser.Id)
            {
                TempData["Error"] = "Bạn chỉ có thể xóa bài viết của mình.";
                return RedirectToAction(nameof(Details), new { id });
            }

            _db.ForumPosts.Remove(post);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã xóa bài viết!";
            return RedirectToAction(nameof(Index));
        }

        // POST /Forum/AddComment
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int postId, string content, int? parentCommentId)
        {
            if (CurrentUser == null) return RequireLogin();

            var post = await _db.ForumPosts.FindAsync(postId);
            if (post == null) return NotFound();
            if (post.IsLocked)
            {
                TempData["Error"] = "Bài viết đã bị khóa, không thể bình luận.";
                return RedirectToAction(nameof(Details), new { id = postId });
            }
            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["Error"] = "Vui lòng nhập nội dung bình luận.";
                return RedirectToAction(nameof(Details), new { id = postId });
            }

            _db.ForumComments.Add(new ForumComment
            {
                PostId          = postId,
                UserId          = CurrentUser.Id,
                ParentCommentId = parentCommentId,
                Content         = content.Trim(),
                CreatedAt       = DateTime.Now
            });
            await _db.SaveChangesAsync();

            TempData["Success"] = "Đã gửi bình luận!";
            return RedirectToAction(nameof(Details), new { id = postId });
        }

        // POST /Forum/DeleteComment
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int id, int postId)
        {
            if (CurrentUser == null) return RequireLogin();

            var comment = await _db.ForumComments.FindAsync(id);
            if (comment != null && comment.UserId == CurrentUser.Id)
            {
                _db.ForumComments.Remove(comment);
                await _db.SaveChangesAsync();
                TempData["Success"] = "Đã xóa bình luận!";
            }
            return RedirectToAction(nameof(Details), new { id = postId });
        }

        // POST /Forum/ToggleLike
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleLike(int postId)
        {
            if (CurrentUser == null) return RequireLogin();

            var post = await _db.ForumPosts.FindAsync(postId);
            if (post == null) return NotFound();

            var like = await _db.ForumLikes
                .FirstOrDefaultAsync(l => l.PostId == postId && l.UserId == CurrentUser.Id);

            if (like != null)
                _db.ForumLikes.Remove(like);
            else
                _db.ForumLikes.Add(new ForumLike { PostId = postId, UserId = CurrentUser.Id });

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = postId });
        }
    }
}
