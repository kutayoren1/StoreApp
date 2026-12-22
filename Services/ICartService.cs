using StoreApp.ViewModels;

namespace StoreApp.Services
{
    public record CartActionResult(bool Success, string Message, CartViewModel Cart);

    public interface ICartService
    {
        Task<CartViewModel> GetCartAsync();
        Task<CartActionResult> AddItemAsync(int productId, int quantity = 1);
        Task<CartActionResult> UpdateQuantityAsync(int productId, int quantity);
        Task<CartActionResult> RemoveItemAsync(int productId);
        Task<CartActionResult> ApplyCouponAsync(string code);
        Task<CartViewModel> RemoveCouponAsync();
        void ClearCart();
        int GetCartItemCount();
    }
}
