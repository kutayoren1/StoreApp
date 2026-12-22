using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;
using StoreApp.Services;
using StoreApp.ViewModels;

namespace StoreApp.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CmsUsersController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasherService _passwordHasher;

        public CmsUsersController(AppDbContext context, IPasswordHasherService passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        [HttpGet("cms/users")]
        public async Task<IActionResult> Index()
        {
            var users = await _context.Users
                .AsNoTracking()
                .Include(u => u.Orders)
                .OrderByDescending(u => u.Role == "Admin")
                .ThenByDescending(u => u.CreatedAt)
                .ToListAsync();
            return View(users);
        }

        [HttpPost("cms/users/create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CmsUserCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Lütfen tüm kullanıcı alanlarını geçerli biçimde doldurun.";
                return RedirectToAction(nameof(Index));
            }

            var username = model.Username.Trim();
            if (await _context.Users.AnyAsync(u => u.Username == username))
            {
                TempData["ErrorMessage"] = $"'{username}' kullanıcı adı zaten mevcut.";
                return RedirectToAction(nameof(Index));
            }

            var allowedRole = model.Role is "Admin" or "Editor" or "Customer" ? model.Role : "Editor";

            _context.Users.Add(new User
            {
                Username = username,
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim().ToLowerInvariant(),
                PasswordHash = _passwordHasher.HashPassword(model.Password),
                Role = allowedRole,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"'{username}' ({allowedRole}) kullanıcısı eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cms/users/toggle-active")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var currentUserId = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : 0;
            if (id == currentUserId)
            {
                TempData["ErrorMessage"] = "Kendi hesabınızı pasife alamazsınız.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            user.IsActive = !user.IsActive;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"'{user.Username}' {(user.IsActive ? "aktifleştirildi" : "pasifleştirildi")}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cms/users/role")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRole(int id, string role)
        {
            var currentUserId = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : 0;
            if (id == currentUserId && role != "Admin")
            {
                TempData["ErrorMessage"] = "Kendi Admin yetkinizi kaldıramazsınız.";
                return RedirectToAction(nameof(Index));
            }

            if (role is not ("Admin" or "Editor" or "Customer"))
            {
                TempData["ErrorMessage"] = "Geçersiz rol seçimi.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            user.Role = role;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"'{user.Username}' rolü '{role}' olarak güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cms/users/reset-password")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(int id, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
            {
                TempData["ErrorMessage"] = "Yeni şifre en az 6 karakter olmalıdır.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            user.PasswordHash = _passwordHasher.HashPassword(newPassword);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"'{user.Username}' kullanıcısının şifresi güncellendi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
