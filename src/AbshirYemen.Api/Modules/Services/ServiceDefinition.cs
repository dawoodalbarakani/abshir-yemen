namespace AbshirYemen.Api.Modules.Services;

public enum ServiceDeliveryType
{
    Platform,
    Partner,
    GuidanceOnly
}

public sealed class ServiceDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? CategoryId { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public ServiceDeliveryType DeliveryType { get; set; }
    public string ProviderName { get; set; } = "Abshir Yemen";
    public Guid? ProviderOrganizationId { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class ServiceCategory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string NameAr { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
}

public sealed class ServiceRequirement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ServiceId { get; set; }
    public string NameAr { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public bool IsRequired { get; set; } = true;
    public string AllowedMimeTypes { get; set; } = "application/pdf,image/jpeg,image/png";
    public long MaxFileSizeBytes { get; set; } = 5 * 1024 * 1024;
    public int SortOrder { get; set; }
}
