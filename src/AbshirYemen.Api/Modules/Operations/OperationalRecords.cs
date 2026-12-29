namespace AbshirYemen.Api.Modules.Operations;

public sealed class Appointment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid? ApplicationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public DateTimeOffset StartsAt { get; set; }
    public string Status { get; set; } = "Requested";
}

public sealed class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Channel { get; set; } = "InApp";
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ReadAt { get; set; }
}

public sealed class PaymentRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid? ApplicationId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "YER";
    public string Status { get; set; } = "Pending";
    public string Provider { get; set; } = "Sandbox";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public interface IPaymentGateway
{
    Task<PaymentInitiationResult> InitiateAsync(Guid paymentId, decimal amount, string currency, CancellationToken cancellationToken);
}

public sealed record PaymentInitiationResult(string ProviderReference, string Status);

public sealed class SandboxPaymentGateway : IPaymentGateway
{
    public Task<PaymentInitiationResult> InitiateAsync(Guid paymentId, decimal amount, string currency, CancellationToken cancellationToken) =>
        Task.FromResult(new PaymentInitiationResult($"sandbox-{paymentId:N}", "Initiated"));
}

public sealed class PartnerIntegration
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string IntegrationType { get; set; } = "Manual";
    public bool IsEnabled { get; set; }
    public bool HasAuthorization { get; set; }
}

public sealed class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string ResourceId { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
