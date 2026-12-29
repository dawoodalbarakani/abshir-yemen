namespace AbshirYemen.Api.Modules.Organizations;

public static class OrganizationPolicy
{
    private static readonly HashSet<string> AllowedMemberRoles =
        new(StringComparer.Ordinal) { "OrganizationAdmin", "ServiceOfficer", "Member" };

    public static string? ValidateOrganization(string? name, string? registrationReference)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 200)
            return "Organization name is required and must not exceed 200 characters.";
        if (registrationReference?.Trim().Length > 100)
            return "Registration reference must not exceed 100 characters.";
        return null;
    }

    public static bool CanManageMembers(string? role) =>
        string.Equals(role, "OrganizationAdmin", StringComparison.Ordinal);

    public static bool TryNormalizeMemberRole(string? role, out string normalized)
    {
        normalized = role?.Trim() ?? string.Empty;
        return AllowedMemberRoles.Contains(normalized);
    }
}
