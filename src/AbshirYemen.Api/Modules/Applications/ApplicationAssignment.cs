namespace AbshirYemen.Api.Modules.Applications;
public sealed class ApplicationAssignment
{
 public Guid Id { get; set; } = Guid.NewGuid();
 public Guid ApplicationId { get; set; }
 public Guid OrganizationId { get; set; }
 public Guid AssignedToUserId { get; set; }
 public Guid AssignedByUserId { get; set; }
 public string? Note { get; set; }
 public DateTimeOffset AssignedAt { get; set; } = DateTimeOffset.UtcNow;
}