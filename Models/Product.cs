using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StoreApp.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ürün adı zorunludur.")]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ürün açıklaması zorunludur.")]
        [StringLength(2000)]
        public string Description { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(0.01, 9999999, ErrorMessage = "Fiyat 0'dan büyük olmalıdır.")]
        public decimal Price { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? OriginalPrice { get; set; }

        [Range(0, 100000, ErrorMessage = "Stok negatif olamaz.")]
        public int? Stock { get; set; }

        [StringLength(500)]
        public string? ImageUrl { get; set; }

        [StringLength(80)]
        public string? Brand { get; set; }

        [StringLength(50)]
        public string? Sku { get; set; }

        public bool IsFeatured { get; set; } = true;

        public bool IsActive { get; set; } = true;

        public int? CategoryId { get; set; }
        public Category? Category { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public ICollection<ProductReview> Reviews { get; set; } = new List<ProductReview>();

        [NotMapped]
        public int EffectiveStock => Stock ?? 0;

        [NotMapped]
        public bool IsInStock => EffectiveStock > 0;

        [NotMapped]
        public bool HasDiscount => OriginalPrice.HasValue && OriginalPrice.Value > Price;

        [NotMapped]
        public int DiscountPercentage => HasDiscount
            ? (int)Math.Round((1m - (Price / OriginalPrice!.Value)) * 100m)
            : 0;

        [NotMapped]
        public double AverageRating => Reviews.Count > 0
            ? Math.Round(Reviews.Where(r => r.IsApproved).Select(r => (double)r.Rating).DefaultIfEmpty(0).Average(), 1)
            : 0;

        [NotMapped]
        public int ReviewCount => Reviews.Count(r => r.IsApproved);
    }
}
