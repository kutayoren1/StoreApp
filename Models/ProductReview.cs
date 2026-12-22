using System.ComponentModel.DataAnnotations;

namespace StoreApp.Models
{
    public class ProductReview
    {
        public int Id { get; set; }

        public int ProductId { get; set; }
        public Product? Product { get; set; }

        [Required(ErrorMessage = "Adınız zorunludur.")]
        [StringLength(80)]
        public string AuthorName { get; set; } = string.Empty;

        [Range(1, 5, ErrorMessage = "Puan 1 ile 5 arasında olmalıdır.")]
        public int Rating { get; set; } = 5;

        [Required(ErrorMessage = "Yorum metni zorunludur.")]
        [StringLength(1000)]
        public string Comment { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsApproved { get; set; } = true;
    }
}
