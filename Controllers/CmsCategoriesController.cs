using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;

namespace StoreApp.Controllers
{
    [Authorize(Roles = "Admin,Editor")]
    public class CmsCategoriesController : Controller
    {
        private readonly AppDbContext _context;

        public CmsCategoriesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("cms/categories")]
        public async Task<IActionResult> Index()
        {
            var categories = await _context.Categories
                .AsNoTracking()
                .Include(c => c.Products)
                .OrderBy(c => c.DisplayOrder)
                .ThenBy(c => c.Name)
                .ToListAsync();
            return View(categories);
        }

        [HttpPost("cms/categories/create")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name, string? description, string? icon, int displayOrder = 0)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "Kategori adı boş olamaz.";
                return RedirectToAction(nameof(Index));
            }

            var slug = GenerateSlug(name);
            var baseSlug = slug;
            int suffix = 1;
            while (await _context.Categories.AnyAsync(c => c.Slug == slug))
            {
                slug = $"{baseSlug}-{suffix++}";
            }

            var category = new Category
            {
                Name = name.Trim(),
                Slug = slug,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                Icon = string.IsNullOrWhiteSpace(icon) ? "bi-grid" : icon.Trim(),
                DisplayOrder = displayOrder,
                IsActive = true
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"'{category.Name}' kategorisi oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cms/categories/update")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int id, string name, string? description, string? icon, int displayOrder, bool isActive)
        {
            var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["ErrorMessage"] = "Kategori adı boş olamaz.";
                return RedirectToAction(nameof(Index));
            }

            category.Name = name.Trim();
            category.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
            category.Icon = string.IsNullOrWhiteSpace(icon) ? "bi-grid" : icon.Trim();
            category.DisplayOrder = displayOrder;
            category.IsActive = isActive;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"'{category.Name}' kategorisi güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("cms/categories/delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (category == null) return NotFound();

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"'{category.Name}' kategorisi silindi (ürünler korundu).";
            return RedirectToAction(nameof(Index));
        }

        private static string GenerateSlug(string input)
        {
            var s = input.Trim().ToLowerInvariant()
                .Replace("ç", "c").Replace("ğ", "g").Replace("ı", "i")
                .Replace("ö", "o").Replace("ş", "s").Replace("ü", "u");
            s = Regex.Replace(s, @"[^a-z0-9]+", "-").Trim('-');
            return string.IsNullOrWhiteSpace(s) ? "kategori" : s;
        }
    }
}
