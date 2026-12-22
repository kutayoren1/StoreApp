using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;
using StoreApp.Services;
using StoreApp.ViewModels;

namespace StoreApp.Controllers
{
    [Authorize(Roles = "Admin,Editor")]
    public class CmsProductsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IImageService _imageService;

        public CmsProductsController(AppDbContext context, IImageService imageService)
        {
            _context = context;
            _imageService = imageService;
        }

        [HttpGet("cms/products")]
        [HttpGet("CmsProducts")]
        [HttpGet("CmsProducts/Index")]
        public async Task<IActionResult> Index(string? search, int? categoryId, string? stockFilter)
        {
            var query = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(p =>
                    p.Name.ToLower().Contains(term) ||
                    (p.Brand != null && p.Brand.ToLower().Contains(term)) ||
                    (p.Sku != null && p.Sku.ToLower().Contains(term)));
            }

            if (categoryId.HasValue)
            {
                query = query.Where(p => p.CategoryId == categoryId.Value);
            }

            query = stockFilter switch
            {
                "low" => query.Where(p => (p.Stock ?? 0) > 0 && (p.Stock ?? 0) <= 5),
                "out" => query.Where(p => (p.Stock ?? 0) == 0),
                "in" => query.Where(p => (p.Stock ?? 0) > 5),
                _ => query
            };

            var allProducts = await _context.Products.AsNoTracking().ToListAsync();

            var vm = new CmsProductsIndexViewModel
            {
                Products = await query.OrderByDescending(p => p.Id).ToListAsync(),
                Categories = await _context.Categories.AsNoTracking().OrderBy(c => c.DisplayOrder).ToListAsync(),
                Search = search,
                CategoryId = categoryId,
                StockFilter = stockFilter,
                TotalProducts = allProducts.Count,
                LowStockCount = allProducts.Count(p => (p.Stock ?? 0) > 0 && (p.Stock ?? 0) <= 5),
                OutOfStockCount = allProducts.Count(p => (p.Stock ?? 0) == 0)
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var vm = new ProductFormViewModel
            {
                IsActive = true,
                IsFeatured = true,
                Stock = 10,
                Categories = await GetCategorySelectListAsync()
            };
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductFormViewModel model)
        {
            if (model.OriginalPrice.HasValue && model.OriginalPrice.Value <= model.Price)
            {
                ModelState.AddModelError(nameof(model.OriginalPrice), "İndirimsiz fiyat satış fiyatından büyük olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                model.Categories = await GetCategorySelectListAsync();
                return View(model);
            }

            string? savedImageUrl = null;
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var upload = await _imageService.SaveProductImageAsync(model.ImageFile);
                if (!upload.Success)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), upload.ErrorMessage ?? "Görsel yüklenemedi.");
                    model.Categories = await GetCategorySelectListAsync();
                    return View(model);
                }
                savedImageUrl = upload.ImageUrl;
            }

            var product = new Product
            {
                Name = model.Name.Trim(),
                Description = model.Description.Trim(),
                Price = model.Price,
                OriginalPrice = model.OriginalPrice,
                Stock = model.Stock,
                Brand = string.IsNullOrWhiteSpace(model.Brand) ? null : model.Brand.Trim(),
                Sku = string.IsNullOrWhiteSpace(model.Sku) ? null : model.Sku.Trim().ToUpperInvariant(),
                CategoryId = model.CategoryId,
                IsFeatured = model.IsFeatured,
                IsActive = model.IsActive,
                ImageUrl = savedImageUrl ?? "/ProductImages/nike_air_force_image.jpg",
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            if (string.IsNullOrWhiteSpace(product.Sku))
            {
                product.Sku = $"STR-{product.Id:D4}";
                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = $"'{product.Name}' başarıyla eklendi!";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Update(int id)
        {
            var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            var vm = new ProductFormViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                OriginalPrice = product.OriginalPrice,
                Stock = product.EffectiveStock,
                Brand = product.Brand,
                Sku = product.Sku,
                CategoryId = product.CategoryId,
                IsFeatured = product.IsFeatured,
                IsActive = product.IsActive,
                ExistingImageUrl = product.ImageUrl,
                Categories = await GetCategorySelectListAsync()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(ProductFormViewModel model)
        {
            var existingProduct = await _context.Products.FirstOrDefaultAsync(p => p.Id == model.Id);
            if (existingProduct == null)
            {
                return NotFound();
            }

            if (model.OriginalPrice.HasValue && model.OriginalPrice.Value <= model.Price)
            {
                ModelState.AddModelError(nameof(model.OriginalPrice), "İndirimsiz fiyat satış fiyatından büyük olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                model.ExistingImageUrl = existingProduct.ImageUrl;
                model.Categories = await GetCategorySelectListAsync();
                return View(model);
            }

            string? oldImageToCleanup = null;
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var upload = await _imageService.SaveProductImageAsync(model.ImageFile);
                if (!upload.Success)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), upload.ErrorMessage ?? "Görsel yüklenemedi.");
                    model.ExistingImageUrl = existingProduct.ImageUrl;
                    model.Categories = await GetCategorySelectListAsync();
                    return View(model);
                }

                oldImageToCleanup = existingProduct.ImageUrl;
                existingProduct.ImageUrl = upload.ImageUrl;
            }

            existingProduct.Name = model.Name.Trim();
            existingProduct.Description = model.Description.Trim();
            existingProduct.Price = model.Price;
            existingProduct.OriginalPrice = model.OriginalPrice;
            existingProduct.Stock = model.Stock;
            existingProduct.Brand = string.IsNullOrWhiteSpace(model.Brand) ? null : model.Brand.Trim();
            existingProduct.Sku = string.IsNullOrWhiteSpace(model.Sku) ? $"STR-{existingProduct.Id:D4}" : model.Sku.Trim().ToUpperInvariant();
            existingProduct.CategoryId = model.CategoryId;
            existingProduct.IsFeatured = model.IsFeatured;
            existingProduct.IsActive = model.IsActive;
            existingProduct.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(oldImageToCleanup))
            {
                var referencedElsewhere = await _context.Products.AnyAsync(p => p.Id != existingProduct.Id && p.ImageUrl == oldImageToCleanup);
                _imageService.DeleteProductImageIfUnused(oldImageToCleanup, referencedElsewhere);
            }

            TempData["SuccessMessage"] = $"'{existingProduct.Name}' güncellendi!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Silinmek istenen ürün bulunamadı.";
                return RedirectToAction(nameof(Index));
            }

            var imageUrl = product.ImageUrl;
            var name = product.Name;

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            if (!string.IsNullOrWhiteSpace(imageUrl))
            {
                var referencedElsewhere = await _context.Products.AnyAsync(p => p.ImageUrl == imageUrl);
                _imageService.DeleteProductImageIfUnused(imageUrl, referencedElsewhere);
            }

            TempData["SuccessMessage"] = $"'{name}' başarıyla silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return NotFound();

            product.IsActive = !product.IsActive;
            product.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = product.IsActive
                ? $"'{product.Name}' yayına alındı."
                : $"'{product.Name}' pasife çekildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> QuickRestock(int id, int addStock = 10)
        {
            var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product == null) return NotFound();

            product.Stock = product.EffectiveStock + Math.Clamp(addStock, 1, 1000);
            product.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"'{product.Name}' stoğu {product.Stock} adede yükseltildi.";
            return RedirectToAction("Index", "CmsDashboard");
        }

        [HttpGet("cms/products/export")]
        public async Task<IActionResult> ExportCsv()
        {
            var products = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .OrderBy(p => p.Id)
                .ToListAsync();

            var sb = new StringBuilder();
            sb.AppendLine("Id;SKU;Ürün Adı;Marka;Kategori;Satış Fiyatı;Liste Fiyatı;Stok;Öne Çıkan;Aktif");
            foreach (var p in products)
            {
                static string Esc(string? s) => $"\"{(s ?? string.Empty).Replace("\"", "\"\"")}\"";
                sb.AppendLine($"{p.Id};{Esc(p.Sku)};{Esc(p.Name)};{Esc(p.Brand)};{Esc(p.Category?.Name)};{p.Price:F2};{p.OriginalPrice?.ToString("F2") ?? ""};{p.EffectiveStock};{(p.IsFeatured ? "Evet" : "Hayır")};{(p.IsActive ? "Evet" : "Hayır")}");
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"StoreApp-Urunler-{DateTime.Now:yyyyMMdd}.csv");
        }

        private async Task<List<SelectListItem>> GetCategorySelectListAsync()
        {
            return await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.DisplayOrder)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
                })
                .ToListAsync();
        }
    }
}
