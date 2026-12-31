using System.Security.Claims;
using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Identity;
using AbshirYemen.Api.Modules.Operations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AbshirYemen.Api.Modules.Organizations;

public static class OrganizationAdministrationEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationAdministrationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/admin/organizations")
            .RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapGet("/", async (AppDbContext db, CancellationToken ct) =>
            Results.Ok(await db.Organizations.AsNoTracking().OrderBy(x => x.Name)
                .Select(x => new { x.Id, x.Name, x.RegistrationReference, x.IsActive, x.CreatedAt }).ToListAsync(ct)));

        group.MapPost("/", async (CreateOrganizationRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();
            var error = OrganizationPolicy.ValidateOrganization(request.Name, request.RegistrationReference);
            if (error is not null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["organization"] = [error] });
            var organization = new Organization { Name = request.Name.Trim(), RegistrationReference = request.RegistrationReference?.Trim() ?? string.Empty, IsActive = request.IsActive };
            db.Organizations.Add(organization);
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "organization.created", ResourceType = "organization", ResourceId = organization.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/admin/organizations/{organization.Id}", organization);
        });

        group.MapPut("/{organizationId:guid}", async (Guid organizationId, UpdateOrganizationRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();
            var organization = await db.Organizations.SingleOrDefaultAsync(x => x.Id == organizationId, ct);
            if (organization is null) return Results.NotFound();
            var error = OrganizationPolicy.ValidateOrganization(request.Name, request.RegistrationReference);
            if (error is not null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["organization"] = [error] });
            organization.Name = request.Name.Trim();
            organization.RegistrationReference = request.RegistrationReference?.Trim() ?? string.Empty;
            organization.IsActive = request.IsActive;
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "organization.updated", ResourceType = "organization", ResourceId = organization.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { organization.Id, organization.Name, organization.RegistrationReference, organization.IsActive });
        });

        group.MapPost("/{organizationId:guid}/members", async (Guid organizationId, AddOrganizationMemberRequest request, ClaimsPrincipal principal, AppDbContext db, UserManager<AppUser> users, CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();
            var organization = await db.Organizations.SingleOrDefaultAsync(x => x.Id == organizationId && x.IsActive, ct);
            if (organization is null) return Results.NotFound(new { message = "Active organization was not found." });
            if (!OrganizationPolicy.TryNormalizeMemberRole(request.Role, out var role))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["Role must be OrganizationAdmin, ServiceOfficer, or Member."] });
            if (string.IsNullOrWhiteSpace(request.Email))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["email"] = ["A registered user email is required."] });
            var user = await users.FindByEmailAsync(request.Email.Trim());
            if (user is null) return Results.NotFound(new { message = "A registered user with this email was not found." });
            if (await db.OrganizationMembers.AnyAsync(x => x.OrganizationId == organizationId && x.UserId == user.Id, ct))
                return Results.Conflict(new { message = "The user is already a member of this organization." });
            var member = new OrganizationMember { OrganizationId = organizationId, UserId = user.Id, Role = role };
            db.OrganizationMembers.Add(member);
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "organization.member_added", ResourceType = "organization_member", ResourceId = member.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/admin/organizations/{organizationId}/members/{member.Id}",
                new { member.Id, member.OrganizationId, member.UserId, member.Role, user.Email, user.FullName, member.JoinedAt });
        });

        group.MapPut("/{organizationId:guid}/members/{memberId:guid}", async (Guid organizationId, Guid memberId, UpdateOrganizationMemberRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();
            if (!OrganizationPolicy.TryNormalizeMemberRole(request.Role, out var role))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["Role must be OrganizationAdmin, ServiceOfficer, or Member."] });
            var member = await db.OrganizationMembers.SingleOrDefaultAsync(x => x.Id == memberId && x.OrganizationId == organizationId, ct);
            if (member is null) return Results.NotFound();
            member.Role = role;
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "organization.member_role_changed", ResourceType = "organization_member", ResourceId = member.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { member.Id, member.OrganizationId, member.UserId, member.Role });
        });

        group.MapDelete("/{organizationId:guid}/members/{memberId:guid}", async (Guid organizationId, Guid memberId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();
            var member = await db.OrganizationMembers.SingleOrDefaultAsync(x => x.Id == memberId && x.OrganizationId == organizationId, ct);
            if (member is null) return Results.NotFound();
            db.OrganizationMembers.Remove(member);
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "organization.member_removed", ResourceType = "organization_member", ResourceId = member.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        group.MapGet("/{organizationId:guid}/members", async (Guid organizationId, AppDbContext db, CancellationToken ct) =>
        {
            if (!await db.Organizations.AnyAsync(x => x.Id == organizationId, ct)) return Results.NotFound();
            var members = await db.OrganizationMembers.AsNoTracking()
                .Where(x => x.OrganizationId == organizationId)
                .Join(db.Users, member => member.UserId, user => user.Id,
                    (member, user) => new { member.Id, member.OrganizationId, member.UserId, member.Role, user.Email, user.FullName, member.JoinedAt })
                .OrderBy(x => x.FullName).ToListAsync(ct);
            return Results.Ok(members);
        });

        return app;
    }

    private static Guid? GetActorId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}

public sealed record CreateOrganizationRequest(string Name, string? RegistrationReference = null, bool IsActive = true);
public sealed record UpdateOrganizationRequest(string Name, string? RegistrationReference = null, bool IsActive = true);
public sealed record AddOrganizationMemberRequest(string Email, string Role = "Member");
public sealed record UpdateOrganizationMemberRequest(string Role);
