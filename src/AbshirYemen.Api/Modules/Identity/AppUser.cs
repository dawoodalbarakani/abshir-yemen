using Microsoft.AspNetCore.Identity;

namespace AbshirYemen.Api.Modules.Identity;

public sealed class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = string.Empty;
    public string PreferredLanguage { get; set; } = "ar";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
