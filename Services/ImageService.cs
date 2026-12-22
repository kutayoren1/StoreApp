namespace StoreApp.Services
{
    public class ImageService : IImageService
    {
        private const long MaxFileBytes = 5 * 1024 * 1024; // 5 MB
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private readonly IWebHostEnvironment _env;
        private readonly ILogger<ImageService> _logger;

        public ImageService(IWebHostEnvironment env, ILogger<ImageService> logger)
        {
            _env = env;
            _logger = logger;
        }

        public async Task<ImageUploadResult> SaveProductImageAsync(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return new ImageUploadResult(false, null, "Lütfen bir görsel dosyası seçin.");
            }

            if (file.Length > MaxFileBytes)
            {
                return new ImageUploadResult(false, null, "Görsel boyutu en fazla 5 MB olabilir.");
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
            {
                return new ImageUploadResult(false, null, "Yalnızca .jpg, .jpeg, .png veya .webp formatları desteklenir.");
            }

            // Validate magic bytes so disguised non-image files cannot be uploaded
            byte[] header = new byte[12];
            using (var checkStream = file.OpenReadStream())
            {
                var bytesRead = await checkStream.ReadAsync(header.AsMemory(0, header.Length));
                if (!HasValidImageSignature(header, bytesRead, extension))
                {
                    return new ImageUploadResult(false, null, "Yüklenen dosya geçerli bir görsel içeriğine sahip değil.");
                }
            }

            var uploadsFolder = Path.Combine(_env.WebRootPath, "ProductImages");
            Directory.CreateDirectory(uploadsFolder);

            var uniqueFileName = $"{Guid.NewGuid():N}{extension}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return new ImageUploadResult(true, $"/ProductImages/{uniqueFileName}", null);
        }

        public void DeleteProductImageIfUnused(string? imageUrl, bool stillReferencedElsewhere)
        {
            if (stillReferencedElsewhere || string.IsNullOrWhiteSpace(imageUrl))
            {
                return;
            }

            if (!imageUrl.StartsWith("/ProductImages/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var fileName = Path.GetFileName(imageUrl);
            // Keep bundled starter images intact
            if (fileName.Equals("nike_air_force_image.jpg", StringComparison.OrdinalIgnoreCase) ||
                fileName.Equals("air_zoom_15_image.jpg", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                var uploadsFolder = Path.Combine(_env.WebRootPath, "ProductImages");
                var fullPath = Path.GetFullPath(Path.Combine(uploadsFolder, fileName));
                if (fullPath.StartsWith(Path.GetFullPath(uploadsFolder), StringComparison.OrdinalIgnoreCase)
                    && File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Eski ürün görseli silinemedi: {ImageUrl}", imageUrl);
            }
        }

        private static bool HasValidImageSignature(byte[] header, int bytesRead, string extension)
        {
            if (bytesRead < 4) return false;

            // JPEG: FF D8 FF
            if (extension is ".jpg" or ".jpeg")
            {
                return header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
            }

            // PNG: 89 50 4E 47 0D 0A 1A 0A
            if (extension == ".png")
            {
                return bytesRead >= 8 &&
                       header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                       header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
            }

            // WebP: RIFF....WEBP
            if (extension == ".webp")
            {
                return bytesRead >= 12 &&
                       header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                       header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
            }

            return false;
        }
    }
}
