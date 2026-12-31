namespace AbshirYemen.Api.Modules.Operations;

public static class NotificationPolicy
{
    public static string? Validate(string? title, string? body)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 160)
            return "Notification title is required and must not exceed 160 characters.";
        if (string.IsNullOrWhiteSpace(body) || body.Trim().Length > 4000)
            return "Notification body is required and must not exceed 4,000 characters.";
        return null;
    }
}
