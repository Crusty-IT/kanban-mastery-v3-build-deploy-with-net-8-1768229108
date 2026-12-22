namespace KanbanApp.Backend.Services;

public class ImageStorage
{
    private readonly string _root;

    public ImageStorage(IWebHostEnvironment environment)
    {
        _root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
    }

    public async Task<string> SaveAsync(IFormFile file, string folder, string? name = null)
    {
        var directory = Path.Combine(_root, folder);
        Directory.CreateDirectory(directory);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{name ?? Guid.NewGuid().ToString("N")}{extension}";
        await using var stream = new FileStream(Path.Combine(directory, fileName), FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/{folder}/{fileName}";
    }

    public void Delete(string? url)
    {
        if (string.IsNullOrEmpty(url) || url.StartsWith("http")) return;

        var path = Path.Combine(_root, url.TrimStart('/'));
        if (File.Exists(path)) File.Delete(path);
    }

    public void Delete(IEnumerable<string?> urls)
    {
        foreach (var url in urls)
            Delete(url);
    }
}
