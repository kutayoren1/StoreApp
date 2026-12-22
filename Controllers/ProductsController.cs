using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;
using StoreApp.ViewModels;

namespace StoreApp.Controllers
{
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;

        public ProductsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? category,
            string? brand,
            decimal? minPrice,
            decimal? maxPrice,
            bool onlyDiscounted = false,
            bool includeOutOfStock = false,
            string sortBy = "featured",
            int page = 1)
        {
            const int pageSize = 9;
            if (page < 1) page = 1;

            var query = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Reviews)
                .Where(p => p.IsActive);

            if (!includeOutOfStock)
            {
                query = query.Where(p => (p.Stock ?? 0) > 0);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(p =>
                    p.Name.ToLower().Contains(term) ||
                    p.Description.ToLower().Contains(term) ||
                    (p.Brand != null && p.Brand.ToLower().Contains(term)) ||
                    (p.Sku != null && p.Sku.ToLower().Contains(term)));
            }

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(p => p.Category != null && p.Category.Slug == category);
            }

            if (!string.IsNullOrWhiteSpace(brand))
            {
                query = query.Where(p => p.Brand == brand);
            }

            if (minPrice.HasValue)
            {
                query = query.Where(p => p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= maxPrice.Value);
            }

            if (onlyDiscounted)
            {
                query = query.Where(p => p.OriginalPrice.HasValue && p.OriginalPrice.Value > p.Price);
            }

            query = sortBy switch
            {
                "newest" => query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id),
                "price_asc" => query.OrderBy(p => p.Price),
                "price_desc" => query.OrderByDescending(p => p.Price),
                "rating" => query.OrderByDescending(p => p.Reviews.Where(r => r.IsApproved).Select(r => (double?)r.Rating).Average() ?? 0).ThenByDescending(p => p.Id),
                _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.Id)
            };

            var totalItems = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
            if (page > totalPages) page = totalPages;

            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.DisplayOrder)
                .Select(c => new CategorySummaryViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Slug = c.Slug,
                    Icon = c.Icon,
                    ProductCount = c.Products.Count(p => p.IsActive && (p.Stock ?? 0) > 0)
                })
                .ToListAsync();

            var brands = await _context.Products
                .AsNoTracking()
                .Where(p => p.IsActive && p.Brand != null && p.Brand != "")
                .Select(p => p.Brand!)
                .Distinct()
                .OrderBy(b => b)
                .ToListAsync();

            var vm = new ProductCatalogViewModel
            {
                Products = products,
                Categories = categories,
                Brands = brands,
                Search = search,
                CategorySlug = category,
                Brand = brand,
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                OnlyDiscounted = onlyDiscounted,
                IncludeOutOfStock = includeOutOfStock,
                SortBy = sortBy,
                CurrentPage = page,
                PageSize = pageSize,
                TotalItems = totalItems
            };

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Reviews.Where(r => r.IsApproved).OrderByDescending(r => r.CreatedAt))
                .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);

            if (product == null)
            {
                return NotFound();
            }

            var relatedQuery = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Reviews)
                .Where(p => p.Id != id && p.IsActive && (p.Stock ?? 0) > 0);

            if (product.CategoryId.HasValue)
            {
                relatedQuery = relatedQuery.OrderByDescending(p => p.CategoryId == product.CategoryId)
                    .ThenByDescending(p => p.Id);
            }
            else
            {
                relatedQuery = relatedQuery.OrderByDescending(p => p.Id);
            }

            var related = await relatedQuery.Take(4).ToListAsync();

            var vm = new ProductDetailViewModel
            {
                Product = product,
                Reviews = product.Reviews.ToList(),
                RelatedProducts = related,
                NewReview = new ProductReviewInputViewModel
                {
                    ProductId = product.Id,
                    AuthorName = User.Identity?.IsAuthenticated == true
                        ? (User.FindFirst("FullName")?.Value ?? User.Identity.Name ?? string.Empty)
                        : string.Empty
                }
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(ProductReviewInputViewModel input)
        {
            var productExists = await _context.Products.AnyAsync(p => p.Id == input.ProductId && p.IsActive);
            if (!productExists)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Lütfen yorum formundaki tüm zorunlu alanları doğru doldurun.";
                return RedirectToAction(nameof(Details), new { id = input.ProductId });
            }

            var review = new ProductReview
            {
                ProductId = input.ProductId,
                AuthorName = input.AuthorName.Trim(),
                Rating = Math.Clamp(input.Rating, 1, 5),
                Comment = input.Comment.Trim(),
                CreatedAt = DateTime.UtcNow,
                IsApproved = true
            };

            _context.ProductReviews.Add(review);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Değerlendirmeniz eklendi, teşekkür ederiz!";
            return RedirectToAction(nameof(Details), new { id = input.ProductId });
        }

        [HttpGet]
        public async Task<IActionResult> LiveSearch(string? q)
        {
            if (string.IsNullOrWhiteSpace(q) || q.Trim().Length < 2)
            {
                return Json(Array.Empty<object>());
            }

            var term = q.Trim().ToLower();
            var matches = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => p.IsActive && (p.Stock ?? 0) > 0 &&
                            (p.Name.ToLower().Contains(term) ||
                             (p.Brand != null && p.Brand.ToLower().Contains(term)) ||
                             (p.Category != null && p.Category.Name.ToLower().Contains(term))))
                .OrderByDescending(p => p.IsFeatured)
                .Take(6)
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    brand = p.Brand ?? "StoreApp",
                    category = p.Category != null ? p.Category.Name : "",
                    price = p.Price,
                    imageUrl = p.ImageUrl ?? "/ProductImages/nike_air_force_image.jpg"
                })
                .ToListAsync();

            return Json(matches);
        }

        [HttpGet]
        public IActionResult Wishlist()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> WishlistItems(string? ids)
        {
            if (string.IsNullOrWhiteSpace(ids))
            {
                return Json(Array.Empty<object>());
            }

            var parsedIds = ids.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s.Trim(), out var v) ? v : 0)
                .Where(v => v > 0)
                .Distinct()
                .Take(50)
                .ToList();

            if (parsedIds.Count == 0)
            {
                return Json(Array.Empty<object>());
            }

            var products = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => parsedIds.Contains(p.Id) && p.IsActive)
                .Select(p => new
                {
                    id = p.Id,
                    name = p.Name,
                    brand = p.Brand ?? "StoreApp",
                    category = p.Category != null ? p.Category.Name : "",
                    price = p.Price,
                    originalPrice = p.OriginalPrice,
                    stock = p.Stock ?? 0,
                    imageUrl = p.ImageUrl ?? "/ProductImages/nike_air_force_image.jpg"
                })
                .ToListAsync();

            return Json(products);
        }
    }
}
