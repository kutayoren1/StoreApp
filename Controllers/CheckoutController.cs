using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.Models;
using StoreApp.Services;
using StoreApp.ViewModels;

namespace StoreApp.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ICartService _cartService;

        public CheckoutController(AppDbContext context, ICartService cartService)
        {
            _context = context;
            _cartService = cartService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var cart = await _cartService.GetCartAsync();
            if (cart.Items.Count == 0)
            {
                TempData["ErrorMessage"] = "Ödeme adımına geçmek için sepetinizde en az bir ürün bulunmalıdır.";
                return RedirectToAction("Index", "Cart");
            }

            var vm = new CheckoutViewModel { Cart = cart };

            if (User.Identity?.IsAuthenticated == true)
            {
                vm.CustomerName = User.FindFirst("FullName")?.Value ?? User.Identity.Name ?? string.Empty;
                vm.CustomerEmail = User.FindFirst(ClaimTypes.Email)?.Value ?? string.Empty;
            }

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel model)
        {
            var cart = await _cartService.GetCartAsync();
            model.Cart = cart;

            if (cart.Items.Count == 0)
            {
                TempData["ErrorMessage"] = "Sepetiniz boş.";
                return RedirectToAction("Index", "Cart");
            }

            ModelState.Remove(nameof(CheckoutViewModel.Cart));
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var productIds = cart.Items.Select(i => i.ProductId).ToList();
                var dbProducts = await _context.Products
                    .Where(p => productIds.Contains(p.Id) && p.IsActive)
                    .ToDictionaryAsync(p => p.Id);

                foreach (var item in cart.Items)
                {
                    if (!dbProducts.TryGetValue(item.ProductId, out var dbProduct) || dbProduct.EffectiveStock < item.Quantity)
                    {
                        ModelState.AddModelError("", $"'{item.ProductName}' için yeterli stok kalmadı. Lütfen sepetinizi güncelleyin.");
                        await transaction.RollbackAsync();
                        return View(model);
                    }
                }

                int? currentUserId = null;
                var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(userIdStr, out var uid))
                {
                    currentUserId = uid;
                }

                var orderNumber = $"STR-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
                while (await _context.Orders.AnyAsync(o => o.OrderNumber == orderNumber))
                {
                    orderNumber = $"STR-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
                }

                var order = new Order
                {
                    OrderNumber = orderNumber,
                    CustomerName = model.CustomerName.Trim(),
                    CustomerEmail = model.CustomerEmail.Trim(),
                    CustomerPhone = model.CustomerPhone.Trim(),
                    ShippingAddress = model.ShippingAddress.Trim(),
                    City = model.City.Trim(),
                    Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
                    PaymentMethod = model.PaymentMethod,
                    SubTotal = cart.SubTotal,
                    DiscountAmount = cart.DiscountAmount,
                    CouponCode = cart.CouponCode,
                    ShippingCost = cart.ShippingCost,
                    TotalAmount = cart.TotalAmount,
                    Status = OrderStatus.Confirmed,
                    CreatedAt = DateTime.UtcNow,
                    UserId = currentUserId
                };

                foreach (var item in cart.Items)
                {
                    var dbProduct = dbProducts[item.ProductId];
                    dbProduct.Stock = dbProduct.EffectiveStock - item.Quantity;
                    dbProduct.UpdatedAt = DateTime.UtcNow;

                    order.Items.Add(new OrderItem
                    {
                        ProductId = dbProduct.Id,
                        ProductName = dbProduct.Name,
                        ProductImageUrl = dbProduct.ImageUrl,
                        UnitPrice = dbProduct.Price,
                        Quantity = item.Quantity
                    });
                }

                if (!string.IsNullOrWhiteSpace(cart.CouponCode))
                {
                    var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Code == cart.CouponCode);
                    if (coupon != null)
                    {
                        coupon.UsageCount++;
                    }
                }

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _cartService.ClearCart();

                return RedirectToAction(nameof(Success), new { orderNumber = order.OrderNumber });
            }
            catch
            {
                await transaction.RollbackAsync();
                ModelState.AddModelError("", "Sipariş oluşturulurken beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.");
                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Success(string orderNumber)
        {
            if (string.IsNullOrWhiteSpace(orderNumber))
            {
                return RedirectToAction("Index", "Home");
            }

            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
    }
}
