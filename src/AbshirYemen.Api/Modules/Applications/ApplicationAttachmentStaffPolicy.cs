namespace AbshirYemen.Api.Modules.Applications;

public static class ApplicationAttachmentStaffPolicy
{
    public static bool CanReview(string? role, bool isAssigned) =>
        role == "OrganizationAdmin" || (role == "ServiceOfficer" && isAssigned);
}
