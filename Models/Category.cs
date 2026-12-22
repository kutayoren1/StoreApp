using System.ComponentModel.DataAnnotations;

namespace StoreApp.Models
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kategori adı zorunludur.")]
        [StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Slug zorunludur.")]
        [StringLength(100)]
        public string Slug { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Description { get; set; }

        [StringLength(60)]
        public string Icon { get; set; } = "bi-grid";

        public int DisplayOrder { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}
