namespace AbshirYemen.Api.Modules.Services;

public static class ServiceCatalogPolicy
{
    public const long MaximumFileSizeBytes = 50L * 1024 * 1024;

    public static bool TryNormalizeSlug(string? value, out string normalized)
    {
        normalized = value?.Trim().ToLowerInvariant() ?? string.Empty;

        if (normalized.Length is 0 or > 100 ||
            !char.IsAsciiLetterOrDigit(normalized[0]) ||
            !char.IsAsciiLetterOrDigit(normalized[^1]) ||
            normalized.Contains("--", StringComparison.Ordinal))
        {
            normalized = string.Empty;
            return false;
        }

        return normalized.All(character =>
            char.IsAsciiLetterOrDigit(character) || character == '-');
    }

    public static string? ValidateCategory(string? nameAr, int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(nameAr) || nameAr.Trim().Length > 200)
            return "A category name in Arabic is required and must not exceed 200 characters.";

        if (sortOrder is < 0 or > 100_000)
            return "Sort order must be between 0 and 100000.";

        return null;
    }

    public static string? ValidateRequirement(
        string? nameAr,
        string? descriptionAr,
        string? allowedMimeTypes,
        long maxFileSizeBytes,
        int sortOrder)
    {
        if (string.IsNullOrWhiteSpace(nameAr) || nameAr.Trim().Length > 200)
            return "A requirement name in Arabic is required and must not exceed 200 characters.";

        if (descriptionAr?.Length > 1000)
            return "Requirement description must not exceed 1000 characters.";

        if (string.IsNullOrWhiteSpace(allowedMimeTypes) || allowedMimeTypes.Length > 512)
            return "At least one allowed MIME type is required.";

        var mimeTypes = allowedMimeTypes.Split(',', StringSplitOptions.None)
            .Select(value => value.Trim())
            .ToArray();

        if (mimeTypes.Length is 0 or > 10 || mimeTypes.Any(type => !IsValidMimeType(type)))
            return "Allowed MIME types must contain between 1 and 10 valid comma-separated MIME types.";

        if (maxFileSizeBytes is < 1 or > MaximumFileSizeBytes)
            return $"Maximum file size must be between 1 byte and {MaximumFileSizeBytes} bytes.";

        if (sortOrder is < 0 or > 100_000)
            return "Sort order must be between 0 and 100000.";

        return null;
    }

    private static bool IsValidMimeType(string value)
    {
        var parts = value.Split('/');
        return parts.Length == 2 &&
               parts.All(part => part.Length is > 0 and <= 127 &&
                   part.All(character =>
                       char.IsAsciiLetterOrDigit(character) ||
                       character is '.' or '+' or '-'));
    }
}
