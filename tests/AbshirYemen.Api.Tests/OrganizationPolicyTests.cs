using AbshirYemen.Api.Modules.Organizations;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class OrganizationPolicyTests
{
    [Fact]
    public void Organization_requires_a_non_empty_name_within_limit()
    {
        Assert.NotNull(OrganizationPolicy.ValidateOrganization(" ", null));
        Assert.NotNull(OrganizationPolicy.ValidateOrganization(new string('x', 201), null));
        Assert.Null(OrganizationPolicy.ValidateOrganization("مؤسسة تجريبية", "REG-001"));
    }

    [Fact]
    public void Organization_registration_reference_is_length_limited()
    {
        Assert.NotNull(OrganizationPolicy.ValidateOrganization("مؤسسة", new string('x', 101)));
    }

    [Theory]
    [InlineData("OrganizationAdmin")]
    [InlineData("ServiceOfficer")]
    [InlineData("Member")]
    public void Only_supported_membership_roles_are_accepted(string role)
    {
        Assert.True(OrganizationPolicy.TryNormalizeMemberRole(role, out var normalized));
        Assert.Equal(role, normalized);
    }

    [Theory]
    [InlineData("PlatformAdmin")]
    [InlineData("organizationadmin")]
    [InlineData("Owner")]
    [InlineData("")]
    public void Unsupported_roles_are_rejected(string role)
    {
        Assert.False(OrganizationPolicy.TryNormalizeMemberRole(role, out _));
    }

    [Fact]
    public void Only_organization_admin_can_manage_members()
    {
        Assert.True(OrganizationPolicy.CanManageMembers("OrganizationAdmin"));
        Assert.False(OrganizationPolicy.CanManageMembers("ServiceOfficer"));
        Assert.False(OrganizationPolicy.CanManageMembers("Member"));
        Assert.False(OrganizationPolicy.CanManageMembers(null));
    }
}
