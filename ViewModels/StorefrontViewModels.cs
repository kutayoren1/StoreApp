using StoreApp.Models;

namespace StoreApp.ViewModels
{
    public class HomeIndexViewModel
    {
        public List<Product> FeaturedProducts { get; set; } = new();
        public List<Product> NewArrivals { get; set; } = new();
        public List<CategorySummaryViewModel> Categories { get; set; } = new();
        public int TotalProductCount { get; set; }
        public int TotalCategoryCount { get; set; }
        public Coupon? HighlightCoupon { get; set; }
    }

    public class CategorySummaryViewModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Icon { get; set; } = "bi-grid";
        public int ProductCount { get; set; }
    }

    public class ProductCatalogViewModel
    {
        public List<Product> Products { get; set; } = new();
        public List<CategorySummaryViewModel> Categories { get; set; } = new();
        public List<string> Brands { get; set; } = new();

        public string? Search { get; set; }
        public string? CategorySlug { get; set; }
        public string? Brand { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public bool OnlyDiscounted { get; set; }
        public bool IncludeOutOfStock { get; set; }
        public string SortBy { get; set; } = "featured";

        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 9;
        public int TotalItems { get; set; }
        public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);
    }

    public class ProductDetailViewModel
    {
        public Product Product { get; set; } = new();
        public List<ProductReview> Reviews { get; set; } = new();
        public List<Product> RelatedProducts { get; set; } = new();
        public ProductReviewInputViewModel NewReview { get; set; } = new();
    }

    public class ProductReviewInputViewModel
    {
        public int ProductId { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Adınız zorunludur.")]
        [System.ComponentModel.DataAnnotations.StringLength(80)]
        public string AuthorName { get; set; } = string.Empty;

        [System.ComponentModel.DataAnnotations.Range(1, 5, ErrorMessage = "1 ile 5 arasında puan seçin.")]
        public int Rating { get; set; } = 5;

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Lütfen yorumunuzu yazın.")]
        [System.ComponentModel.DataAnnotations.StringLength(1000)]
        public string Comment { get; set; } = string.Empty;
    }
}
