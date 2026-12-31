using System.Security.Claims;
using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Operations;
using Microsoft.EntityFrameworkCore;

namespace AbshirYemen.Api.Modules.Applications;

public static class OrganizationApplicationAttachmentEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationApplicationAttachmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/organizations/{organizationId:guid}/applications/{applicationId:guid}/attachments")
            .RequireAuthorization();

        group.MapGet("/", async (Guid organizationId, Guid applicationId, ClaimsPrincipal principal,
            AppDbContext db, CancellationToken ct) =>
        {
            if (!TryUser(principal, out var userId)) return Results.Unauthorized();
            var role = await GetAuthorizedRole(db, organizationId, applicationId, userId, ct);
            if (role is null) return Results.NotFound();

            var items = await db.ApplicationAttachments.AsNoTracking()
                .Where(x => x.ApplicationId == applicationId)
                .OrderBy(x => x.UploadedAt)
                .Select(x => new { x.Id, x.FileName, x.ContentType, x.SizeBytes, x.Sha256Checksum,
                    x.Status, x.UploadedAt, x.ReviewedAt, x.ReviewNote })
                .ToListAsync(ct);
            return Results.Ok(items);
        }).WithName("ListOrganizationApplicationAttachments");

        group.MapGet("/{attachmentId:guid}/content", async (Guid organizationId, Guid applicationId,
            Guid attachmentId, ClaimsPrincipal principal, AppDbContext db,
            IApplicationFileStorage storage, CancellationToken ct) =>
        {
            if (!TryUser(principal, out var userId)) return Results.Unauthorized();
            var role = await GetAuthorizedRole(db, organizationId, applicationId, userId, ct);
            if (role is null) return Results.NotFound();

            var attachment = await db.ApplicationAttachments.AsNoTracking()
                .Where(x => x.Id == attachmentId && x.ApplicationId == applicationId)
                .Select(x => new { x.StorageKey, x.FileName, x.ContentType })
                .SingleOrDefaultAsync(ct);
            if (attachment is null) return Results.NotFound();
            var stream = await storage.OpenReadAsync(attachment.StorageKey, ct);
            return stream is null ? Results.NotFound() : Results.File(stream, attachment.ContentType, attachment.FileName);
        }).WithName("DownloadOrganizationApplicationAttachment");

        group.MapPost("/{attachmentId:guid}/review", async (Guid organizationId, Guid applicationId,
            Guid attachmentId, ReviewApplicationAttachmentRequest request, ClaimsPrincipal principal,
            AppDbContext db, CancellationToken ct) =>
        {
            if (!TryUser(principal, out var userId)) return Results.Unauthorized();
            var role = await GetAuthorizedRole(db, organizationId, applicationId, userId, ct);
            if (role is null || !ApplicationAttachmentStaffPolicy.CanReview(role, await IsAssigned(db, organizationId, applicationId, userId, ct)))
                return Results.NotFound();

            var error = ApplicationAttachmentPolicy.ValidateReview(request.Status, request.Note);
            if (error is not null)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["review"] = [error] });

            var attachment = await db.ApplicationAttachments.SingleOrDefaultAsync(
                x => x.Id == attachmentId && x.ApplicationId == applicationId, ct);
            if (attachment is null) return Results.NotFound();
            if (!ApplicationAttachmentPolicy.CanTransition(attachment.Status, request.Status))
                return Results.Conflict(new { message = "The document cannot transition from its current review status." });

            attachment.Status = request.Status;
            attachment.ReviewedByUserId = userId;
            attachment.ReviewedAt = DateTimeOffset.UtcNow;
            attachment.ReviewNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = userId, Action = "organization.application_attachment_reviewed",
                ResourceType = "application_attachment", ResourceId = attachment.Id.ToString()
            });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { attachment.Id, attachment.Status, attachment.ReviewedAt, attachment.ReviewNote });
        }).WithName("ReviewOrganizationApplicationAttachment");

        return app;
    }

    private static async Task<string?> GetAuthorizedRole(AppDbContext db, Guid organizationId,
        Guid applicationId, Guid userId, CancellationToken ct)
    {
        var member = await db.OrganizationMembers.AsNoTracking()
            .Where(x => x.OrganizationId == organizationId && x.UserId == userId)
            .Select(x => x.Role).SingleOrDefaultAsync(ct);
        if (member is null || !ApplicationStaffPolicy.CanAccessQueue(member)) return null;

        var belongsToOrganization = await db.Applications.AsNoTracking()
            .Join(db.Services, a => a.ServiceId, s => s.Id, (a, s) => new { a.Id, s.ProviderOrganizationId })
            .AnyAsync(x => x.Id == applicationId && x.ProviderOrganizationId == organizationId, ct);
        if (!belongsToOrganization) return null;
        if (member == "ServiceOfficer" && !await IsAssigned(db, organizationId, applicationId, userId, ct)) return null;
        return member;
    }

    private static Task<bool> IsAssigned(AppDbContext db, Guid organizationId, Guid applicationId,
        Guid userId, CancellationToken ct) =>
        db.ApplicationAssignments.AsNoTracking().AnyAsync(x => x.OrganizationId == organizationId &&
            x.ApplicationId == applicationId && x.AssignedToUserId == userId, ct);

    private static bool TryUser(ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}
