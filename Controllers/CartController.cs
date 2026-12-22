using Microsoft.AspNetCore.Mvc;
using StoreApp.Services;

namespace StoreApp.Controllers
{
    public class CartController : Controller
    {
        private readonly ICartService _cartService;

        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var cart = await _cartService.GetCartAsync();
            return View(cart);
        }

        [HttpGet]
        public async Task<IActionResult> SummaryJson()
        {
            var cart = await _cartService.GetCartAsync();
            return Json(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
        {
            var result = await _cartService.AddItemAsync(productId, quantity);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAjax(int productId, int quantity = 1)
        {
            var result = await _cartService.AddItemAsync(productId, quantity);
            return Json(new
            {
                success = result.Success,
                message = result.Message,
                itemCount = result.Cart.TotalItemCount,
                cart = result.Cart
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateAjax(int productId, int quantity)
        {
            var result = await _cartService.UpdateQuantityAsync(productId, quantity);
            return Json(new
            {
                success = result.Success,
                message = result.Message,
                itemCount = result.Cart.TotalItemCount,
                cart = result.Cart
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAjax(int productId)
        {
            var result = await _cartService.RemoveItemAsync(productId);
            return Json(new
            {
                success = result.Success,
                message = result.Message,
                itemCount = result.Cart.TotalItemCount,
                cart = result.Cart
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyCoupon(string code)
        {
            var result = await _cartService.ApplyCouponAsync(code);
            TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveCoupon()
        {
            await _cartService.RemoveCouponAsync();
            TempData["SuccessMessage"] = "Kupon kaldırıldı.";
            return RedirectToAction(nameof(Index));
        }
    }
}
