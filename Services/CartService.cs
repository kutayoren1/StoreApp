using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using StoreApp.Data;
using StoreApp.ViewModels;

namespace StoreApp.Services
{
    public class CartService : ICartService
    {
        private const string CartSessionKey = "StoreApp.CartItems";
        private const string CouponSessionKey = "StoreApp.CartCoupon";

        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public CartService(
            IHttpContextAccessor httpContextAccessor,
            AppDbContext context,
            IConfiguration configuration)
        {
            _httpContextAccessor = httpContextAccessor;
            _context = context;
            _configuration = configuration;
        }

        private ISession? Session => _httpContextAccessor.HttpContext?.Session;

        private List<CartSessionItem> ReadSessionItems()
        {
            var json = Session?.GetString(CartSessionKey);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<CartSessionItem>();
            }

            try
            {
                return JsonSerializer.Deserialize<List<CartSessionItem>>(json) ?? new List<CartSessionItem>();
            }
            catch
            {
                return new List<CartSessionItem>();
            }
        }

        private void WriteSessionItems(List<CartSessionItem> items)
        {
            Session?.SetString(CartSessionKey, JsonSerializer.Serialize(items));
        }

        public int GetCartItemCount()
        {
            return ReadSessionItems().Sum(x => x.Quantity);
        }

        public async Task<CartViewModel> GetCartAsync()
        {
            var sessionItems = ReadSessionItems();
            var threshold = _configuration.GetValue<decimal?>("StoreSettings:FreeShippingThreshold") ?? 2500m;
            var standardShipping = _configuration.GetValue<decimal?>("StoreSettings:StandardShippingCost") ?? 79.90m;

            var cart = new CartViewModel
            {
                FreeShippingThreshold = threshold
            };

            if (sessionItems.Count == 0)
            {
                return cart;
            }

            var productIds = sessionItems.Select(x => x.ProductId).Distinct().ToList();
            var products = await _context.Products
                .AsNoTracking()
                .Where(p => productIds.Contains(p.Id) && p.IsActive)
                .ToDictionaryAsync(p => p.Id);

            bool sessionModified = false;
            var cleanedItems = new List<CartSessionItem>();

            foreach (var item in sessionItems)
            {
                if (!products.TryGetValue(item.ProductId, out var product) || !product.IsInStock)
                {
                    sessionModified = true;
                    continue;
                }

                var qty = Math.Clamp(item.Quantity, 1, product.EffectiveStock);
                if (qty != item.Quantity)
                {
                    sessionModified = true;
                }

                cleanedItems.Add(new CartSessionItem { ProductId = item.ProductId, Quantity = qty });
                cart.Items.Add(new CartLineViewModel
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    Brand = product.Brand,
                    ImageUrl = product.ImageUrl,
                    UnitPrice = product.Price,
                    OriginalPrice = product.OriginalPrice,
                    Quantity = qty,
                    AvailableStock = product.EffectiveStock
                });
            }

            if (sessionModified)
            {
                WriteSessionItems(cleanedItems);
            }

            cart.SubTotal = cart.Items.Sum(i => i.LineTotal);

            // Re-validate applied coupon against current subtotal
            var savedCode = Session?.GetString(CouponSessionKey);
            if (!string.IsNullOrWhiteSpace(savedCode) && cart.SubTotal > 0)
            {
                var coupon = await _context.Coupons
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Code == savedCode && c.IsActive);

                var isValid = coupon != null &&
                              (!coupon.ExpiresAt.HasValue || coupon.ExpiresAt.Value >= DateTime.UtcNow) &&
                              cart.SubTotal >= coupon.MinOrderAmount;

                if (isValid && coupon != null)
                {
                    cart.CouponCode = coupon.Code;
                    cart.DiscountPercent = coupon.DiscountPercent;
                    cart.DiscountAmount = Math.Round(cart.SubTotal * (coupon.DiscountPercent / 100m), 2);
                }
                else
                {
                    Session?.Remove(CouponSessionKey);
                }
            }

            var discountedSubTotal = Math.Max(0, cart.SubTotal - cart.DiscountAmount);
            cart.ShippingCost = cart.Items.Count == 0
                ? 0
                : (discountedSubTotal >= threshold ? 0 : standardShipping);
            cart.TotalAmount = discountedSubTotal + cart.ShippingCost;

            return cart;
        }

        public async Task<CartActionResult> AddItemAsync(int productId, int quantity = 1)
        {
            if (quantity < 1) quantity = 1;

            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);

            if (product == null)
            {
                return new CartActionResult(false, "Ürün bulunamadı.", await GetCartAsync());
            }

            if (!product.IsInStock)
            {
                return new CartActionResult(false, "Bu ürün şu anda stokta yok.", await GetCartAsync());
            }

            var items = ReadSessionItems();
            var existing = items.FirstOrDefault(i => i.ProductId == productId);
            var desiredQty = (existing?.Quantity ?? 0) + quantity;

            if (desiredQty > product.EffectiveStock)
            {
                desiredQty = product.EffectiveStock;
                if (existing != null) existing.Quantity = desiredQty;
                else items.Add(new CartSessionItem { ProductId = productId, Quantity = desiredQty });
                WriteSessionItems(items);
                return new CartActionResult(true, $"Stok sınırı nedeniyle sepetinizde en fazla {product.EffectiveStock} adet bulunabilir.", await GetCartAsync());
            }

            if (existing != null)
            {
                existing.Quantity = desiredQty;
            }
            else
            {
                items.Add(new CartSessionItem { ProductId = productId, Quantity = desiredQty });
            }

            WriteSessionItems(items);
            return new CartActionResult(true, $"{product.Name} sepete eklendi!", await GetCartAsync());
        }

        public async Task<CartActionResult> UpdateQuantityAsync(int productId, int quantity)
        {
            var items = ReadSessionItems();
            var existing = items.FirstOrDefault(i => i.ProductId == productId);

            if (existing == null)
            {
                return new CartActionResult(false, "Ürün sepette bulunamadı.", await GetCartAsync());
            }

            if (quantity <= 0)
            {
                items.Remove(existing);
                WriteSessionItems(items);
                return new CartActionResult(true, "Ürün sepetten kaldırıldı.", await GetCartAsync());
            }

            var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
            if (product == null || !product.IsInStock)
            {
                items.Remove(existing);
                WriteSessionItems(items);
                return new CartActionResult(false, "Ürün artık stokta bulunmuyor.", await GetCartAsync());
            }

            existing.Quantity = Math.Min(quantity, product.EffectiveStock);
            WriteSessionItems(items);
            var msg = quantity > product.EffectiveStock
                ? $"Maksimum stok adedi ({product.EffectiveStock}) uygulandı."
                : "Sepet güncellendi.";
            return new CartActionResult(true, msg, await GetCartAsync());
        }

        public async Task<CartActionResult> RemoveItemAsync(int productId)
        {
            var items = ReadSessionItems();
            items.RemoveAll(i => i.ProductId == productId);
            WriteSessionItems(items);
            return new CartActionResult(true, "Ürün sepetten çıkarıldı.", await GetCartAsync());
        }

        public async Task<CartActionResult> ApplyCouponAsync(string code)
        {
            var normalized = (code ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return new CartActionResult(false, "Lütfen bir kupon kodu girin.", await GetCartAsync());
            }

            var cart = await GetCartAsync();
            if (cart.Items.Count == 0)
            {
                return new CartActionResult(false, "Kupon uygulamak için sepetinizde ürün olmalıdır.", cart);
            }

            var coupon = await _context.Coupons
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Code == normalized && c.IsActive);

            if (coupon == null)
            {
                return new CartActionResult(false, "Geçersiz veya pasif kupon kodu.", cart);
            }

            if (coupon.ExpiresAt.HasValue && coupon.ExpiresAt.Value < DateTime.UtcNow)
            {
                return new CartActionResult(false, "Bu kuponun kullanım süresi dolmuş.", cart);
            }

            if (cart.SubTotal < coupon.MinOrderAmount)
            {
                return new CartActionResult(false, $"Bu kupon için minimum sepet tutarı {coupon.MinOrderAmount:N0} ₺ olmalıdır.", cart);
            }

            Session?.SetString(CouponSessionKey, coupon.Code);
            var updatedCart = await GetCartAsync();
            return new CartActionResult(true, $"'{coupon.Code}' kuponu uygulandı! %{coupon.DiscountPercent} indirim kazandınız.", updatedCart);
        }

        public async Task<CartViewModel> RemoveCouponAsync()
        {
            Session?.Remove(CouponSessionKey);
            return await GetCartAsync();
        }

        public void ClearCart()
        {
            Session?.Remove(CartSessionKey);
            Session?.Remove(CouponSessionKey);
        }
    }
}
