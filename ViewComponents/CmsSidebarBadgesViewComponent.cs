using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;

namespace StoreApp.ViewComponents
{
    public class CmsSidebarBadgesViewModel
    {
        public int PendingOrders { get; set; }
        public int UnreadMessages { get; set; }
        public int LowStockProducts { get; set; }
    }

    public class CmsSidebarBadgesViewComponent : ViewComponent
    {
        private readonly AppDbContext _context;

        public CmsSidebarBadgesViewComponent(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var vm = new CmsSidebarBadgesViewModel
            {
                PendingOrders = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Pending || o.Status == OrderStatus.Confirmed),
                UnreadMessages = await _context.ContactMessages.CountAsync(m => !m.IsRead),
                LowStockProducts = await _context.Products.CountAsync(p => p.IsActive && (p.Stock ?? 0) <= 5)
            };
            return View(vm);
        }
    }
}
