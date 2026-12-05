namespace AssetX_MVC.Services
{
    public class PhotoStorage
    {
        public const long MaxBytes = 10 * 1024 * 1024;
        public const int MaxPhotos = 8;
        private static readonly string[] Allowed = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly IWebHostEnvironment _env;

        public PhotoStorage(IWebHostEnvironment env)
        {
            _env = env;
        }

        public static string? Check(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!Allowed.Contains(ext)) return $"{file.FileName} isn't a JPG, PNG or WebP image.";
            if (file.Length == 0) return $"{file.FileName} is empty.";
            if (file.Length > MaxBytes) return $"{file.FileName} is larger than 10 MB.";
            return null;
        }

        public async Task<string> SaveAsync(IFormFile file)
        {
            var folder = Path.Combine(_env.WebRootPath, "uploads", "listings");
            Directory.CreateDirectory(folder);
            var name = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
            await using var stream = File.Create(Path.Combine(folder, name));
            await file.CopyToAsync(stream);
            return "/uploads/listings/" + name;
        }

        public void Delete(string path)
        {
            if (!path.StartsWith("/uploads/listings/")) return;
            var full = Path.Combine(_env.WebRootPath, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(full)) File.Delete(full);
        }
    }
}
