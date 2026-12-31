namespace AbshirYemen.Api.Modules.Applications;

public sealed class ApplicationAssignmentHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ApplicationId { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid? PreviousAssignedToUserId { get; set; }
    public Guid AssignedToUserId { get; set; }
    public Guid AssignedByUserId { get; set; }
    public string Action { get; set; } = "Assigned";
    public string? Note { get; set; }
    public DateTimeOffset AssignedAt { get; set; } = DateTimeOffset.UtcNow;

    public static ApplicationAssignmentHistory Create(
        Guid applicationId,
        Guid organizationId,
        Guid? previousAssignedToUserId,
        Guid assignedToUserId,
        Guid assignedByUserId,
        string? note,
        DateTimeOffset assignedAt)
    {
        if (applicationId == Guid.Empty || organizationId == Guid.Empty ||
            assignedToUserId == Guid.Empty || assignedByUserId == Guid.Empty)
            throw new ArgumentException("Assignment identifiers must be non-empty.");
        if (previousAssignedToUserId == Guid.Empty)
            throw new ArgumentException("Previous assignee must be null or a non-empty identifier.");
        if (note?.Trim().Length > 1000)
            throw new ArgumentException("Assignment note must not exceed 1,000 characters.");
        return new ApplicationAssignmentHistory
        {
            ApplicationId = applicationId,
            OrganizationId = organizationId,
            PreviousAssignedToUserId = previousAssignedToUserId,
            AssignedToUserId = assignedToUserId,
            AssignedByUserId = assignedByUserId,
            Action = previousAssignedToUserId.HasValue ? "Reassigned" : "Assigned",
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            AssignedAt = assignedAt
        };
    }
}
