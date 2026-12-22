using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;
using StoreApp.ViewModels;

namespace StoreApp.Controllers
{
    [Authorize(Roles = "Admin,Editor")]
    public class CmsDashboardController : Controller
    {
        private readonly AppDbContext _context;

        public CmsDashboardController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("cms")]
        [HttpGet("cms/dashboard")]
        public async Task<IActionResult> Index()
        {
            var todayStart = DateTime.UtcNow.Date;
            var sevenDaysAgo = todayStart.AddDays(-6);

            var validOrders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.Status != OrderStatus.Cancelled)
                .ToListAsync();

            var revenueLabels = new List<string>();
            var revenueValues = new List<decimal>();
            for (int i = 0; i < 7; i++)
            {
                var day = sevenDaysAgo.AddDays(i);
                revenueLabels.Add(day.ToString("dd MMM"));
                revenueValues.Add(validOrders.Where(o => o.CreatedAt.Date == day).Sum(o => o.TotalAmount));
            }

            var categoryStats = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.DisplayOrder)
                .Select(c => new { c.Name, Count = c.Products.Count })
                .ToListAsync();

            var uncategorizedCount = await _context.Products.CountAsync(p => p.CategoryId == null);

            var catLabels = categoryStats.Select(c => c.Name).ToList();
            var catCounts = categoryStats.Select(c => c.Count).ToList();
            if (uncategorizedCount > 0)
            {
                catLabels.Add("Kategorisiz");
                catCounts.Add(uncategorizedCount);
            }

            var vm = new CmsDashboardViewModel
            {
                TotalRevenue = validOrders.Sum(o => o.TotalAmount),
                TodayRevenue = validOrders.Where(o => o.CreatedAt >= todayStart).Sum(o => o.TotalAmount),
                TotalOrders = await _context.Orders.CountAsync(),
                PendingOrdersCount = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Confirmed),
                ActiveProductsCount = await _context.Products.CountAsync(p => p.IsActive),
                LowStockProductsCount = await _context.Products.CountAsync(p => p.IsActive && (p.Stock ?? 0) <= 5),
                UnreadMessagesCount = await _context.ContactMessages.CountAsync(m => !m.IsRead),
                TotalUsersCount = await _context.Users.CountAsync(),
                TotalReviewsCount = await _context.ProductReviews.CountAsync(),
                RevenueChartLabels = revenueLabels,
                RevenueChartValues = revenueValues,
                CategoryChartLabels = catLabels,
                CategoryChartCounts = catCounts,
                LowStockProducts = await _context.Products
                    .AsNoTracking()
                    .Include(p => p.Category)
                    .Where(p => (p.Stock ?? 0) <= 5)
                    .OrderBy(p => p.Stock ?? 0)
                    .Take(6)
                    .ToListAsync(),
                RecentOrders = await _context.Orders
                    .AsNoTracking()
                    .Include(o => o.Items)
                    .OrderByDescending(o => o.CreatedAt)
                    .Take(6)
                    .ToListAsync(),
                RecentMessages = await _context.ContactMessages
                    .AsNoTracking()
                    .OrderByDescending(m => m.CreatedAt)
                    .Take(5)
                    .ToListAsync()
            };

            return View(vm);
        }
    }
}
