using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;
using StoreApp.Services;
using StoreApp.ViewModels;

namespace StoreApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly IEmailService _emailService;
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;

        public HomeController(IEmailService emailService, ILogger<HomeController> logger, AppDbContext context)
        {
            _emailService = emailService;
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var activeInStockQuery = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.Reviews)
                .Where(p => p.IsActive && (p.Stock ?? 0) > 0);

            var featuredProducts = await activeInStockQuery
                .Where(p => p.IsFeatured)
                .OrderByDescending(p => p.Id)
                .Take(8)
                .ToListAsync();

            if (featuredProducts.Count == 0)
            {
                featuredProducts = await activeInStockQuery
                    .OrderByDescending(p => p.Id)
                    .Take(8)
                    .ToListAsync();
            }

            var newArrivals = await activeInStockQuery
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .Take(4)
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
                    Description = c.Description,
                    Icon = c.Icon,
                    ProductCount = c.Products.Count(p => p.IsActive && (p.Stock ?? 0) > 0)
                })
                .ToListAsync();

            var highlightCoupon = await _context.Coupons
                .AsNoTracking()
                .Where(c => c.IsActive && (!c.ExpiresAt.HasValue || c.ExpiresAt.Value >= DateTime.UtcNow))
                .OrderByDescending(c => c.DiscountPercent)
                .FirstOrDefaultAsync();

            var vm = new HomeIndexViewModel
            {
                FeaturedProducts = featuredProducts,
                NewArrivals = newArrivals,
                Categories = categories,
                TotalProductCount = await activeInStockQuery.CountAsync(),
                TotalCategoryCount = categories.Count,
                HighlightCoupon = highlightCoupon
            };

            return View(vm);
        }

        public IActionResult AboutUs()
        {
            return View();
        }

        [HttpGet]
        public IActionResult Contact()
        {
            return View(new ContactViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(ContactViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Always persist message to the database so it appears in CMS Inbox
            var entity = new ContactMessage
            {
                Name = model.Name.Trim(),
                Email = model.Email.Trim(),
                Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim(),
                Subject = string.IsNullOrWhiteSpace(model.Subject) ? "Genel İletişim" : model.Subject.Trim(),
                Message = model.Message.Trim(),
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.ContactMessages.Add(entity);
            await _context.SaveChangesAsync();

            try
            {
                await _emailService.SendContactEmailAsync(model);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "İletişim mesajı veritabanına kaydedildi ancak SMTP e-postası gönderilemedi.");
            }

            TempData["SuccessMessage"] = "Mesajınız başarıyla alındı! Destek ekibimiz en kısa sürede sizinle iletişime geçecektir.";
            return RedirectToAction(nameof(Contact));
        }

        public IActionResult StatusCodePage(int code)
        {
            ViewData["StatusCode"] = code;
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
