using AbshirYemen.Api.Modules.Applications;
using Xunit;
namespace AbshirYemen.Api.Tests;
public sealed class ApplicationStaffPolicyTests
{
 [Fact] public void Only_admin_can_assign(){Assert.True(ApplicationStaffPolicy.CanAssign("OrganizationAdmin"));Assert.False(ApplicationStaffPolicy.CanAssign("ServiceOfficer"));Assert.False(ApplicationStaffPolicy.CanAssign("Member"));}
 [Fact] public void Officer_can_work_only_on_own_assignment(){var id=Guid.NewGuid();Assert.True(ApplicationStaffPolicy.CanWorkOn("ServiceOfficer",id,id));Assert.False(ApplicationStaffPolicy.CanWorkOn("ServiceOfficer",Guid.NewGuid(),id));Assert.True(ApplicationStaffPolicy.CanWorkOn("OrganizationAdmin",Guid.NewGuid(),id));}
 [Fact] public void Document_request_note_is_required_and_bounded(){Assert.NotNull(ApplicationStaffPolicy.ValidateDocumentRequest(" "));Assert.NotNull(ApplicationStaffPolicy.ValidateDocumentRequest(new string('x',1001)));Assert.Null(ApplicationStaffPolicy.ValidateDocumentRequest("يرجى إرفاق نسخة واضحة من المستند."));}
 [Fact] public void Staff_access_requires_matching_member_service_and_assignment_tenant(){
  var organizationId=Guid.NewGuid();var userId=Guid.NewGuid();
  Assert.True(ApplicationStaffPolicy.CanAccessApplication("ServiceOfficer",organizationId,organizationId,organizationId,userId,userId));
  Assert.False(ApplicationStaffPolicy.CanAccessApplication("ServiceOfficer",organizationId,Guid.NewGuid(),organizationId,userId,userId));
  Assert.False(ApplicationStaffPolicy.CanAccessApplication("ServiceOfficer",organizationId,organizationId,Guid.NewGuid(),userId,userId));
  Assert.False(ApplicationStaffPolicy.CanAccessApplication("ServiceOfficer",organizationId,organizationId,organizationId,Guid.NewGuid(),userId));
  Assert.False(ApplicationStaffPolicy.CanAccessApplication("Member",organizationId,organizationId,organizationId,userId,userId));
  Assert.True(ApplicationStaffPolicy.CanAccessApplication("OrganizationAdmin",organizationId,organizationId,organizationId,Guid.NewGuid(),userId));
 }

}