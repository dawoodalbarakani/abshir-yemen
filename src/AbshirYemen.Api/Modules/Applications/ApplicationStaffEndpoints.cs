using System.Security.Claims;
using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Operations;
using Microsoft.EntityFrameworkCore;
namespace AbshirYemen.Api.Modules.Applications;
public static class ApplicationStaffEndpoints
{
 public static IEndpointRouteBuilder MapApplicationStaffEndpoints(this IEndpointRouteBuilder app)
 {
  var group=app.MapGroup("/api/v1/organizations/{organizationId:guid}/applications").RequireAuthorization();
  group.MapGet("/", async (Guid organizationId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
  {
   if(!TryUser(principal,out var userId)) return Results.Unauthorized();
   var member=await db.OrganizationMembers.AsNoTracking().SingleOrDefaultAsync(x=>x.OrganizationId==organizationId&&x.UserId==userId,ct);
   if(member is null||!ApplicationStaffPolicy.CanAccessQueue(member.Role)) return Results.NotFound();
   var query=db.ApplicationAssignments.AsNoTracking().Where(x=>x.OrganizationId==organizationId)
    .Join(db.Applications,a=>a.ApplicationId,b=>b.Id,(a,b)=>new {a,b})
    .Join(db.Services,x=>x.b.ServiceId,s=>s.Id,(x,s)=>new {x.a,x.b,s});
   query=query.Where(x=>x.s.ProviderOrganizationId==organizationId);
   if(member.Role=="ServiceOfficer") query=query.Where(x=>x.a.AssignedToUserId==userId);
   var items=await query.OrderByDescending(x=>x.a.AssignedAt).Select(x=>new {x.b.Id,x.b.ServiceId,x.b.UserId,x.b.Status,x.b.CreatedAt,x.a.AssignedToUserId,x.a.AssignedAt,x.a.Note}).ToListAsync(ct);
   return Results.Ok(items);
  }).WithName("GetOrganizationApplicationQueue");
  group.MapPost("/{applicationId:guid}/assign",async(Guid organizationId,Guid applicationId,AssignApplicationRequest request,ClaimsPrincipal principal,AppDbContext db,CancellationToken ct)=>
  {
   if(!TryUser(principal,out var actorId)) return Results.Unauthorized();
   var actor=await db.OrganizationMembers.AsNoTracking().SingleOrDefaultAsync(x=>x.OrganizationId==organizationId&&x.UserId==actorId,ct);
   if(actor is null||!ApplicationStaffPolicy.CanAssign(actor.Role)) return Results.NotFound();
   var target=await db.OrganizationMembers.AsNoTracking().SingleOrDefaultAsync(x=>x.OrganizationId==organizationId&&x.UserId==request.AssignedToUserId,ct);
   if(target is null||!ApplicationStaffPolicy.CanAccessQueue(target.Role)) return Results.ValidationProblem(new Dictionary<string,string[]>{{"assignedToUserId",["Assignee must be an organization admin or service officer in this organization."]}});
   var application=await db.Applications.Join(db.Services,a=>a.ServiceId,s=>s.Id,(a,s)=>new {a,s}).Where(x=>x.a.Id==applicationId&&x.s.ProviderOrganizationId==organizationId).Select(x=>x.a).SingleOrDefaultAsync(ct);
   if(application is null) return Results.NotFound();
   var assignment=await db.ApplicationAssignments.SingleOrDefaultAsync(x=>x.ApplicationId==applicationId,ct);
   var action=assignment is null?"application.assigned":"application.reassigned";
   if(assignment is null){assignment=new ApplicationAssignment{ApplicationId=applicationId,OrganizationId=organizationId};db.ApplicationAssignments.Add(assignment);}
   var assignedAt=DateTimeOffset.UtcNow;
   db.ApplicationAssignmentHistory.Add(ApplicationAssignmentHistory.Create(
    applicationId,organizationId,assignment.AssignedToUserId==Guid.Empty?null:assignment.AssignedToUserId,
    request.AssignedToUserId,actorId,request.Note,assignedAt));
   assignment.AssignedToUserId=request.AssignedToUserId;assignment.AssignedByUserId=actorId;assignment.AssignedAt=assignedAt;assignment.Note=string.IsNullOrWhiteSpace(request.Note)?null:request.Note.Trim();
   db.AuditLogs.Add(new AuditLog{ActorUserId=actorId,Action=action,ResourceType="application",ResourceId=applicationId.ToString()});
   db.Notifications.Add(new Notification{UserId=request.AssignedToUserId,Title="تم إسناد طلب إليك",Body=$"تم إسناد الطلب {applicationId} إليك للمراجعة."});
   await db.SaveChangesAsync(ct);
   return Results.Ok(new {assignment.Id,assignment.ApplicationId,assignment.OrganizationId,assignment.AssignedToUserId,assignment.AssignedByUserId,assignment.AssignedAt,assignment.Note});
  }).WithName("AssignOrganizationApplication");
  group.MapPost("/{applicationId:guid}/request-documents",async(Guid organizationId,Guid applicationId,RequestApplicationDocumentsRequest request,ClaimsPrincipal principal,AppDbContext db,CancellationToken ct)=>
  {
   if(!TryUser(principal,out var actorId)) return Results.Unauthorized();
   var error=ApplicationStaffPolicy.ValidateDocumentRequest(request.Note);
   if(error is not null) return Results.ValidationProblem(new Dictionary<string,string[]>{{"note",[error]}});
   var member=await db.OrganizationMembers.AsNoTracking().SingleOrDefaultAsync(x=>x.OrganizationId==organizationId&&x.UserId==actorId,ct);
   if(member is null||!ApplicationStaffPolicy.CanAccessQueue(member.Role)) return Results.NotFound();
   var work=await db.ApplicationAssignments.Join(db.Applications,a=>a.ApplicationId,b=>b.Id,(a,b)=>new {a,b}).Join(db.Services,x=>x.b.ServiceId,s=>s.Id,(x,s)=>new {x.a,x.b,s}).SingleOrDefaultAsync(x=>x.a.ApplicationId==applicationId&&x.a.OrganizationId==organizationId&&x.s.ProviderOrganizationId==organizationId,ct);
   if(work is null||!ApplicationStaffPolicy.CanWorkOn(member.Role,work.a.AssignedToUserId,actorId)) return Results.NotFound();
   if(!ApplicationLifecycle.CanTransition(work.b.Status,ApplicationStatus.AwaitingUser)) return Results.Conflict(new {message="Application cannot currently move to AwaitingUser."});
   var previous=work.b.Status;work.b.Status=ApplicationStatus.AwaitingUser;work.b.UpdatedAt=DateTimeOffset.UtcNow;
   db.ApplicationEvents.Add(new ApplicationEvent{ApplicationId=applicationId,FromStatus=previous,ToStatus=ApplicationStatus.AwaitingUser,ActorUserId=actorId,Note=request.Note.Trim()});
   db.Notifications.Add(new Notification{UserId=work.b.UserId,Title="مطلوب استكمال مستندات الطلب",Body=request.Note.Trim()});
   db.AuditLogs.Add(new AuditLog{ActorUserId=actorId,Action="application.documents_requested",ResourceType="application",ResourceId=applicationId.ToString()});
   await db.SaveChangesAsync(ct);return Results.Ok(new {applicationId,status=work.b.Status});
  }).WithName("RequestApplicationDocuments");
  group.MapGet("/{applicationId:guid}/timeline",async(Guid organizationId,Guid applicationId,ClaimsPrincipal principal,AppDbContext db,CancellationToken ct)=>
  {
   if(!TryUser(principal,out var actorId)) return Results.Unauthorized();
   var member=await db.OrganizationMembers.AsNoTracking().SingleOrDefaultAsync(x=>x.OrganizationId==organizationId&&x.UserId==actorId,ct);
   if(member is null||!ApplicationStaffPolicy.CanAccessQueue(member.Role)) return Results.NotFound();
   var access=await db.ApplicationAssignments.AsNoTracking().Where(x=>x.ApplicationId==applicationId&&x.OrganizationId==organizationId)
    .Join(db.Applications,a=>a.ApplicationId,b=>b.Id,(a,b)=>new {Assignment=a,Application=b})
    .Join(db.Services,x=>x.Application.ServiceId,s=>s.Id,(x,s)=>new {x.Assignment,ServiceOrganizationId=s.ProviderOrganizationId})
    .SingleOrDefaultAsync(ct);
   if(access is null||access.ServiceOrganizationId!=organizationId||
      !ApplicationStaffPolicy.CanAccessApplication(member.Role,organizationId,access.ServiceOrganizationId.Value,
       access.Assignment.OrganizationId,access.Assignment.AssignedToUserId,actorId)) return Results.NotFound();
   var assignment=new {access.Assignment.Id,access.Assignment.AssignedByUserId,access.Assignment.AssignedToUserId,access.Assignment.Note,access.Assignment.AssignedAt};
   var history=await db.ApplicationAssignmentHistory.AsNoTracking().Where(x=>x.ApplicationId==applicationId&&x.OrganizationId==organizationId)
    .OrderBy(x=>x.AssignedAt).Select(x=>new{x.Id,x.PreviousAssignedToUserId,x.AssignedToUserId,x.AssignedByUserId,x.Action,x.Note,x.AssignedAt}).ToListAsync(ct);
   var events=await db.ApplicationEvents.AsNoTracking().Where(x=>x.ApplicationId==applicationId).OrderBy(x=>x.OccurredAt).Select(x=>new{x.Id,x.FromStatus,x.ToStatus,x.ActorUserId,x.Note,x.OccurredAt}).ToListAsync(ct);
   return Results.Ok(new{events,assignment,assignmentHistory=history});
  }).WithName("GetOrganizationApplicationTimeline");
  return app;
 }
 private static bool TryUser(ClaimsPrincipal p,out Guid id)=>Guid.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier),out id);
}
public sealed record AssignApplicationRequest(Guid AssignedToUserId,string? Note);
public sealed record RequestApplicationDocumentsRequest(string Note);