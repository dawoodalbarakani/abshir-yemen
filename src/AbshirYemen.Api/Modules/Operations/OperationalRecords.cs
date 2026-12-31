namespace AbshirYemen.Api.Modules.Operations;

public sealed class Appointment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public Guid? ApplicationId { get; set; }
    public Guid? AppointmentSlotId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public DateTimeOffset StartsAt { get; set; }
    public string Status { get; set; } = "Requested";
}

public sealed class AppointmentSlot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string LocationName { get; set; } = string.Empty;
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public int Capacity { get; set; }
    public int ReservedCount { get; set; }
    public bool IsOpen { get; set; } = true;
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

public sealed class NotificationDeliveryAttempt
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid NotificationId { get; set; }
    public string Channel { get; set; } = "InApp";
    public string Status { get; set; } = "Queued";
    public int AttemptNumber { get; set; } = 1;
    public string? ErrorCode { get; set; }
    public DateTimeOffset AttemptedAt { get; set; } = DateTimeOffset.UtcNow;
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

public sealed class PaymentEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PaymentId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ProviderReference { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}
