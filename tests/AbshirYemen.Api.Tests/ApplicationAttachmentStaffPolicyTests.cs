using AbshirYemen.Api.Modules.Applications;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class ApplicationAttachmentStaffPolicyTests
{
    [Fact]
    public void Organization_admin_can_review_documents_in_their_tenant()
    {
        Assert.True(ApplicationAttachmentStaffPolicy.CanReview("OrganizationAdmin", false));
    }

    [Fact]
    public void Service_officer_can_review_only_when_assigned()
    {
        Assert.True(ApplicationAttachmentStaffPolicy.CanReview("ServiceOfficer", true));
        Assert.False(ApplicationAttachmentStaffPolicy.CanReview("ServiceOfficer", false));
    }

    [Theory]
    [InlineData("Member", true)]
    [InlineData("PlatformAdmin", false)]
    [InlineData(null, false)]
    public void Other_roles_cannot_use_organization_review(string? role, bool assigned)
    {
        Assert.False(ApplicationAttachmentStaffPolicy.CanReview(role, assigned));
    }
}
