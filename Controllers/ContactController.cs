using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DuKyWeb.Data;
using DuKyWeb.Models;

namespace DuKyWeb.Controllers
{
    public class ContactController : BaseController
    {
        private readonly ApplicationDbContext _db;
        public ContactController(ApplicationDbContext db) => _db = db;

        // GET /Contact
        public async Task<IActionResult> Index()
        {
            if (CurrentUser != null)
            {
                ViewBag.MyFeedbacks = await _db.Feedbacks
                    .Where(f => f.UserId == CurrentUser.Id)
                    .OrderByDescending(f => f.Date)
                    .ToListAsync();
            }
            return View(new Feedback());
        }

        // POST /Contact
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(Feedback model)
        {
            ModelState.Remove(nameof(Feedback.UserId));
            ModelState.Remove(nameof(Feedback.Status));

            if (!ModelState.IsValid)
            {
                if (CurrentUser != null)
                {
                    ViewBag.MyFeedbacks = await _db.Feedbacks
                        .Where(f => f.UserId == CurrentUser.Id)
                        .OrderByDescending(f => f.Date)
                        .ToListAsync();
                }
                return View(model);
            }

            model.Date   = DateTime.Now;
            model.UserId = CurrentUser?.Id;
            model.Status = "Chưa xử lý";
            _db.Feedbacks.Add(model);
            await _db.SaveChangesAsync();

            TempData["Success"] = "Cảm ơn bạn! Phản hồi đã được gửi tới hệ thống quản trị Du ký.";
            return RedirectToAction(nameof(Index));
        }
    }
}
