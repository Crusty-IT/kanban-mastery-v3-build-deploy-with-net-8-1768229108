using System.Text.RegularExpressions;

namespace KanbanApp.Backend.Endpoints;

public static class ImageUpload
{
    private const int MaxBytes = 5 * 1024 * 1024;
    private const int MaxPositionLength = 50;
    private const string DefaultPosition = "50% 50%";

    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    public static string? Validate(IFormFile file, string? position = null)
    {
        if (file.Length == 0) return "Image cannot be empty.";
        if (file.Length > MaxBytes) return "Image cannot be bigger than 5 MB.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return "Only JPG, PNG and WEBP images are allowed.";

        if (!HasValidMagicBytes(file, extension))
            return "File content does not match the declared image type.";

        if (!string.IsNullOrWhiteSpace(position) && !IsValidPosition(position))
            return "Invalid position format.";

        return null;
    }

    public static string PositionOrDefault(string? position)
        => string.IsNullOrWhiteSpace(position) ? DefaultPosition : position;

    private static bool IsValidPosition(string position)
        => position.Length <= MaxPositionLength && Regex.IsMatch(position, @"^[\w\s.%]+$");

    private static bool HasValidMagicBytes(IFormFile file, string extension)
    {
        Span<byte> buffer = stackalloc byte[12];
        using var stream = file.OpenReadStream();
        ReadOnlySpan<byte> header = buffer[..stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false)];

        return extension switch
        {
            ".jpg" or ".jpeg" => header.StartsWith<byte>([0xFF, 0xD8, 0xFF]),
            ".png" => header.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47]),
            ".webp" => header.Length == 12 && header.StartsWith("RIFF"u8) && header.EndsWith("WEBP"u8),
            _ => false
        };
    }
}
