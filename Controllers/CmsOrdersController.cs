using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;

namespace StoreApp.Controllers
{
    [Authorize(Roles = "Admin,Editor")]
    public class CmsOrdersController : Controller
    {
        private readonly AppDbContext _context;

        public CmsOrdersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("cms/orders")]
        public async Task<IActionResult> Index(OrderStatus? status, string? search)
        {
            var query = _context.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .AsQueryable();

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(o =>
                    o.OrderNumber.ToLower().Contains(term) ||
                    o.CustomerName.ToLower().Contains(term) ||
                    o.CustomerEmail.ToLower().Contains(term));
            }

            ViewData["SelectedStatus"] = status;
            ViewData["Search"] = search;

            var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
            return View(orders);
        }

        [HttpGet("cms/orders/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();
            return View(order);
        }

        [HttpPost("cms/orders/status")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, OrderStatus status, string? returnTo = null)
        {
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            var previousStatus = order.Status;
            if (previousStatus != status)
            {
                // Restore stock when cancelling a non-cancelled order
                if (status == OrderStatus.Cancelled && previousStatus != OrderStatus.Cancelled)
                {
                    foreach (var item in order.Items.Where(i => i.ProductId.HasValue))
                    {
                        var product = await _context.Products.FindAsync(item.ProductId!.Value);
                        if (product != null)
                        {
                            product.Stock = product.EffectiveStock + item.Quantity;
                        }
                    }
                }
                else if (previousStatus == OrderStatus.Cancelled && status != OrderStatus.Cancelled)
                {
                    foreach (var item in order.Items.Where(i => i.ProductId.HasValue))
                    {
                        var product = await _context.Products.FindAsync(item.ProductId!.Value);
                        if (product != null)
                        {
                            product.Stock = Math.Max(0, product.EffectiveStock - item.Quantity);
                        }
                    }
                }

                order.Status = status;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Sipariş #{order.OrderNumber} durumu '{status.ToTurkishLabel()}' olarak güncellendi.";
            }

            if (returnTo == "details")
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
