using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using StoreApp.Models;

namespace StoreApp.ViewModels
{
    public class ProductFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ürün adı zorunludur.")]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ürün açıklaması zorunludur.")]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Satış fiyatı zorunludur.")]
        [Range(0.01, 9999999, ErrorMessage = "Fiyat 0'dan büyük olmalıdır.")]
        public decimal Price { get; set; }

        [Range(0.01, 9999999, ErrorMessage = "İndirimsiz fiyat 0'dan büyük olmalıdır.")]
        public decimal? OriginalPrice { get; set; }

        [Required(ErrorMessage = "Stok adedi zorunludur.")]
        [Range(0, 100000, ErrorMessage = "Stok negatif olamaz.")]
        public int Stock { get; set; }

        [StringLength(80)]
        public string? Brand { get; set; }

        [StringLength(50)]
        public string? Sku { get; set; }

        public int? CategoryId { get; set; }

        public bool IsFeatured { get; set; } = true;

        public bool IsActive { get; set; } = true;

        public string? ExistingImageUrl { get; set; }

        public IFormFile? ImageFile { get; set; }

        public List<SelectListItem> Categories { get; set; } = new();
    }

    public class CmsProductsIndexViewModel
    {
        public List<Product> Products { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public string? Search { get; set; }
        public int? CategoryId { get; set; }
        public string? StockFilter { get; set; }
        public int TotalProducts { get; set; }
        public int LowStockCount { get; set; }
        public int OutOfStockCount { get; set; }
    }

    public class CmsDashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public decimal TodayRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int PendingOrdersCount { get; set; }
        public int ActiveProductsCount { get; set; }
        public int LowStockProductsCount { get; set; }
        public int UnreadMessagesCount { get; set; }
        public int TotalUsersCount { get; set; }
        public int TotalReviewsCount { get; set; }

        public List<string> RevenueChartLabels { get; set; } = new();
        public List<decimal> RevenueChartValues { get; set; } = new();
        public List<string> CategoryChartLabels { get; set; } = new();
        public List<int> CategoryChartCounts { get; set; } = new();

        public List<Product> LowStockProducts { get; set; } = new();
        public List<Order> RecentOrders { get; set; } = new();
        public List<ContactMessage> RecentMessages { get; set; } = new();
    }

    public class CmsUserCreateViewModel
    {
        [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
        [StringLength(60, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(120)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli e-posta girin.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = "Editor";
    }
}
