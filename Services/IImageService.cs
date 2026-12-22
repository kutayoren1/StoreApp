namespace StoreApp.Services
{
    public record ImageUploadResult(bool Success, string? ImageUrl, string? ErrorMessage);

    public interface IImageService
    {
        Task<ImageUploadResult> SaveProductImageAsync(IFormFile file);
        void DeleteProductImageIfUnused(string? imageUrl, bool stillReferencedElsewhere);
    }
}
