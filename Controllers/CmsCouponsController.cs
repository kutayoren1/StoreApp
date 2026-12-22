using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;

namespace StoreApp.Controllers
{
    [Authorize(Roles = "Admin,Editor")]
    public class CmsCouponsController : Controller
    {
        private readonly AppDbContext _context;

        public CmsCouponsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("cms/coupons")]
        public async Task<IActionResult> Index()
        {
            var coupons = await _context.Coupons
                .AsNoTracking()
                .OrderByDescending(c => c.IsActive)
                .ThenByDescending(c => c.Id)
                .ToListAsync();
            return View(coupons);
        }

        [HttpPost("cms/coupons/create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string code, string? description, int discountPercent, decimal minOrderAmount = 0, DateTime? expiresAt = null)
        {
            var normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(normalized) || discountPercent < 1 || discountPercent > 90)
            {
                TempData["ErrorMessage"] = "Geçerli bir kupon kodu ve %1-%90 arası indirim oranı girin.";
                return RedirectToAction(nameof(Index));
            }

            if (await _context.Coupons.AnyAsync(c => c.Code == normalized))
            {
                TempData["ErrorMessage"] = $"'{normalized}' kupon kodu zaten mevcut.";
                return RedirectToAction(nameof(Index));
            }

            _context.Coupons.Add(new Coupon
            {
                Code = normalized,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                DiscountPercent = discountPercent,
                MinOrderAmount = Math.Max(0, minOrderAmount),
                ExpiresAt = expiresAt,
                IsActive = true
            });
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"'{normalized}' kuponu oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cms/coupons/toggle")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Id == id);
            if (coupon == null) return NotFound();

            coupon.IsActive = !coupon.IsActive;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"'{coupon.Code}' {(coupon.IsActive ? "aktifleştirildi" : "pasifleştirildi")}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cms/coupons/delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Id == id);
            if (coupon == null) return NotFound();

            _context.Coupons.Remove(coupon);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"'{coupon.Code}' kuponu silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
