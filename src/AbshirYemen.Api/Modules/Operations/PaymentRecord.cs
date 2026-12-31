namespace AbshirYemen.Api.Modules.Operations;

public sealed class PaymentRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid? ApplicationId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "YER";
    public string Status { get; set; } = "Pending";
    public string Provider { get; set; } = "Sandbox";
    public string? ProviderReference { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
