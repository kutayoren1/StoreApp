using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;

namespace StoreApp.Controllers
{
    [Authorize(Roles = "Admin,Editor")]
    public class CmsMessagesController : Controller
    {
        private readonly AppDbContext _context;

        public CmsMessagesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("cms/messages")]
        public async Task<IActionResult> Index(bool onlyUnread = false)
        {
            var query = _context.ContactMessages.AsNoTracking().AsQueryable();
            if (onlyUnread)
            {
                query = query.Where(m => !m.IsRead);
            }

            ViewData["OnlyUnread"] = onlyUnread;
            var messages = await query.OrderByDescending(m => m.CreatedAt).ToListAsync();
            return View(messages);
        }

        [HttpPost("cms/messages/toggle-read")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleRead(int id)
        {
            var msg = await _context.ContactMessages.FirstOrDefaultAsync(m => m.Id == id);
            if (msg == null) return NotFound();

            msg.IsRead = !msg.IsRead;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = msg.IsRead ? "Mesaj okundu olarak işaretlendi." : "Mesaj okunmadı olarak işaretlendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cms/messages/note")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveNote(int id, string? adminNote)
        {
            var msg = await _context.ContactMessages.FirstOrDefaultAsync(m => m.Id == id);
            if (msg == null) return NotFound();

            msg.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? null : adminNote.Trim();
            msg.IsRead = true;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Yönetici notu kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cms/messages/delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var msg = await _context.ContactMessages.FirstOrDefaultAsync(m => m.Id == id);
            if (msg == null) return NotFound();

            _context.ContactMessages.Remove(msg);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Mesaj silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
