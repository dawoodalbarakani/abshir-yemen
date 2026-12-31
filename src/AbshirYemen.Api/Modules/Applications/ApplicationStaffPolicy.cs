namespace AbshirYemen.Api.Modules.Applications;
public static class ApplicationStaffPolicy
{
 public static bool CanAccessQueue(string? role) => role is "OrganizationAdmin" or "ServiceOfficer";
 public static bool CanAssign(string? role) => role == "OrganizationAdmin";
 public static bool CanAccessApplication(string? role, Guid memberOrganizationId, Guid serviceOrganizationId, Guid assignmentOrganizationId, Guid assignedTo, Guid actor) =>
  CanAccessQueue(role) && memberOrganizationId == serviceOrganizationId && memberOrganizationId == assignmentOrganizationId &&
  (role == "OrganizationAdmin" || (role == "ServiceOfficer" && assignedTo == actor));
 public static bool CanWorkOn(string? role, Guid assignedTo, Guid actor) => role == "OrganizationAdmin" || (role == "ServiceOfficer" && assignedTo == actor);
 public static string? ValidateDocumentRequest(string? note) => string.IsNullOrWhiteSpace(note) ? "A clear request note is required." : note.Trim().Length > 1000 ? "The request note must not exceed 1,000 characters." : null;
}