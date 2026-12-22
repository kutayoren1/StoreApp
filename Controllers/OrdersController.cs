using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.ViewModels;

namespace StoreApp.Controllers
{
    public class OrdersController : Controller
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Track(string? orderNumber, string? email)
        {
            var vm = new OrderTrackViewModel
            {
                OrderNumber = orderNumber?.Trim(),
                Email = email?.Trim(),
                Searched = !string.IsNullOrWhiteSpace(orderNumber)
            };

            if (vm.Searched)
            {
                var query = _context.Orders
                    .AsNoTracking()
                    .Include(o => o.Items)
                    .Where(o => o.OrderNumber == vm.OrderNumber);

                if (!string.IsNullOrWhiteSpace(vm.Email))
                {
                    var normalizedEmail = vm.Email.ToLower();
                    query = query.Where(o => o.CustomerEmail.ToLower() == normalizedEmail);
                }

                vm.Order = await query.FirstOrDefaultAsync();
            }

            return View(vm);
        }
    }
}
