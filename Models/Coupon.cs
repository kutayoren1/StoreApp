using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace StoreApp.Models
{
    public class Coupon
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kupon kodu zorunludur.")]
        [StringLength(40)]
        public string Code { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Description { get; set; }

        [Range(1, 90, ErrorMessage = "İndirim oranı %1 ile %90 arasında olmalıdır.")]
        public int DiscountPercent { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 999999, ErrorMessage = "Minimum sepet tutarı negatif olamaz.")]
        public decimal MinOrderAmount { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? ExpiresAt { get; set; }

        public int UsageCount { get; set; }
    }
}
