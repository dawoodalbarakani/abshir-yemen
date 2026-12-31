using System.Security.Claims;
using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Identity;
using AbshirYemen.Api.Modules.Operations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AbshirYemen.Api.Modules.Organizations;

public static class OrganizationMemberEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationMemberEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/organizations").RequireAuthorization();

        group.MapGet("/{organizationId:guid}", async (Guid organizationId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            var organization = await db.OrganizationMembers.AsNoTracking()
                .Where(x => x.OrganizationId == organizationId && x.UserId == userId)
                .Join(db.Organizations, member => member.OrganizationId, organization => organization.Id,
                    (member, organization) => new { organization.Id, organization.Name, organization.RegistrationReference, organization.IsActive, member.Role })
                .SingleOrDefaultAsync(ct);
            return organization is null ? Results.NotFound() : Results.Ok(organization);
        });

        group.MapGet("/{organizationId:guid}/members", async (Guid organizationId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            var isMember = await db.OrganizationMembers.AnyAsync(x => x.OrganizationId == organizationId && x.UserId == userId, ct);
            if (!isMember) return Results.NotFound();
            var members = await db.OrganizationMembers.AsNoTracking()
                .Where(x => x.OrganizationId == organizationId)
                .Join(db.Users, member => member.UserId, user => user.Id,
                    (member, user) => new { member.Id, member.Role, user.Email, user.FullName, member.JoinedAt })
                .OrderBy(x => x.FullName).ToListAsync(ct);
            return Results.Ok(members);
        });

        group.MapPost("/{organizationId:guid}/members", async (Guid organizationId, AddOrganizationMemberRequest request,
            ClaimsPrincipal principal, AppDbContext db, UserManager<AppUser> users, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var actorId)) return Results.Unauthorized();
            var actor = await db.OrganizationMembers.AsNoTracking()
                .SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == actorId, ct);
            if (actor is null || !OrganizationPolicy.CanManageMembers(actor.Role)) return Results.NotFound();
            if (!OrganizationPolicy.TryNormalizeMemberRole(request.Role, out var role))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["Unsupported organization role."] });
            if (string.IsNullOrWhiteSpace(request.Email))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["email"] = ["A registered user email is required."] });
            var user = await users.FindByEmailAsync(request.Email.Trim());
            if (user is null) return Results.NotFound(new { message = "Registered user was not found." });
            var organizationIsActive = await db.Organizations.AnyAsync(x => x.Id == organizationId && x.IsActive, ct);
            if (!organizationIsActive) return Results.Conflict(new { message = "Inactive organizations cannot add members." });
            if (await db.OrganizationMembers.AnyAsync(x => x.OrganizationId == organizationId && x.UserId == user.Id, ct))
                return Results.Conflict(new { message = "The user is already a member." });
            var member = new OrganizationMember { OrganizationId = organizationId, UserId = user.Id, Role = role };
            db.OrganizationMembers.Add(member);
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "organization.member_added_by_admin", ResourceType = "organization_member", ResourceId = member.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/organizations/{organizationId}/members/{member.Id}",
                new { member.Id, member.Role, user.Email, user.FullName, member.JoinedAt });
        });

        group.MapPut("/{organizationId:guid}/members/{memberId:guid}", async (Guid organizationId, Guid memberId,
            UpdateOrganizationMemberRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var actorId)) return Results.Unauthorized();
            var actor = await db.OrganizationMembers.AsNoTracking()
                .SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == actorId, ct);
            if (actor is null || !OrganizationPolicy.CanManageMembers(actor.Role)) return Results.NotFound();
            if (!OrganizationPolicy.TryNormalizeMemberRole(request.Role, out var role))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["role"] = ["Unsupported organization role."] });
            var target = await db.OrganizationMembers.SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.Id == memberId, ct);
            if (target is null) return Results.NotFound();
            if (target.Role == "OrganizationAdmin" && role != "OrganizationAdmin" &&
                await db.OrganizationMembers.CountAsync(x => x.OrganizationId == organizationId && x.Role == "OrganizationAdmin", ct) <= 1)
                return Results.Conflict(new { message = "An organization must retain at least one organization administrator." });
            target.Role = role;
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "organization.member_role_changed_by_admin", ResourceType = "organization_member", ResourceId = target.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { target.Id, target.Role });
        });

        group.MapDelete("/{organizationId:guid}/members/{memberId:guid}", async (Guid organizationId, Guid memberId,
            ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var actorId)) return Results.Unauthorized();
            var actor = await db.OrganizationMembers.AsNoTracking()
                .SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == actorId, ct);
            if (actor is null || !OrganizationPolicy.CanManageMembers(actor.Role)) return Results.NotFound();
            var target = await db.OrganizationMembers.SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.Id == memberId, ct);
            if (target is null) return Results.NotFound();
            if (target.Role == "OrganizationAdmin" &&
                await db.OrganizationMembers.CountAsync(x => x.OrganizationId == organizationId && x.Role == "OrganizationAdmin", ct) <= 1)
                return Results.Conflict(new { message = "The last organization administrator cannot be removed." });
            db.OrganizationMembers.Remove(target);
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "organization.member_removed_by_admin", ResourceType = "organization_member", ResourceId = target.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        return app;
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
