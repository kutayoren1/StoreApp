using System.ComponentModel.DataAnnotations;
using StoreApp.Models;

namespace StoreApp.ViewModels
{
    public class CartSessionItem
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public class CartLineViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? Brand { get; set; }
        public string? ImageUrl { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal? OriginalPrice { get; set; }
        public int Quantity { get; set; }
        public int AvailableStock { get; set; }
        public decimal LineTotal => UnitPrice * Quantity;
    }

    public class CartViewModel
    {
        public List<CartLineViewModel> Items { get; set; } = new();
        public string? CouponCode { get; set; }
        public int DiscountPercent { get; set; }
        public decimal SubTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal ShippingCost { get; set; }
        public decimal FreeShippingThreshold { get; set; } = 2500m;
        public decimal TotalAmount { get; set; }

        public int TotalItemCount => Items.Sum(i => i.Quantity);
        public decimal AmountToFreeShipping => Math.Max(0, FreeShippingThreshold - (SubTotal - DiscountAmount));
        public int FreeShippingProgressPercent => FreeShippingThreshold <= 0
            ? 100
            : (int)Math.Min(100, Math.Round(((SubTotal - DiscountAmount) / FreeShippingThreshold) * 100m));
    }

    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(120)]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [StringLength(150)]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(30)]
        public string CustomerPhone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Teslimat adresi zorunludur.")]
        [StringLength(500)]
        public string ShippingAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şehir zorunludur.")]
        [StringLength(80)]
        public string City { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; }

        [Required(ErrorMessage = "Ödeme yöntemi seçin.")]
        [StringLength(50)]
        public string PaymentMethod { get; set; } = "Kredi / Banka Kartı";

        public CartViewModel Cart { get; set; } = new();
    }

    public class OrderTrackViewModel
    {
        public string? OrderNumber { get; set; }
        public string? Email { get; set; }
        public Order? Order { get; set; }
        public bool Searched { get; set; }
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Ad Soyad zorunludur.")]
        [StringLength(120)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kullanıcı adı zorunludur.")]
        [StringLength(60, MinimumLength = 3, ErrorMessage = "Kullanıcı adı en az 3 karakter olmalıdır.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta adresi zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
        [Compare(nameof(Password), ErrorMessage = "Şifreler eşleşmiyor.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class CustomerProfileViewModel
    {
        public User User { get; set; } = new();
        public List<Order> Orders { get; set; } = new();
    }
}
