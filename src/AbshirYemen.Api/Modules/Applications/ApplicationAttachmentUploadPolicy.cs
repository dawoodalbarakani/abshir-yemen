namespace AbshirYemen.Api.Modules.Applications;

public static class ApplicationAttachmentUploadPolicy
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;

    private static readonly IReadOnlyDictionary<string, string> AllowedTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg"
    };

    public static string? ValidateMetadata(string? fileName, string? contentType, long sizeBytes)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Length > 255)
            return "File name is required and must not exceed 255 characters.";
        if (sizeBytes <= 0 || sizeBytes > MaxFileSizeBytes)
            return "File size must be between 1 byte and 10 MB.";
        var extension = Path.GetExtension(fileName);
        if (!AllowedTypes.TryGetValue(extension, out var expectedType) ||
            !string.Equals(expectedType, contentType, StringComparison.OrdinalIgnoreCase))
            return "Only PDF, PNG and JPEG files are allowed.";
        return null;
    }

    public static bool HasValidSignature(string contentType, ReadOnlySpan<byte> header) =>
        contentType.ToLowerInvariant() switch
        {
            "application/pdf" => header.StartsWith("%PDF-"u8),
            "image/png" => header.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            "image/jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            _ => false
        };
}
