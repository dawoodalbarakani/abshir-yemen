using System.Security.Claims;
using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Operations;
using Microsoft.EntityFrameworkCore;

namespace AbshirYemen.Api.Modules.Applications;

public static class ApplicationAttachmentEndpoints
{
    public static IEndpointRouteBuilder MapApplicationAttachmentEndpoints(this IEndpointRouteBuilder app)
    {
        var ownerGroup = app.MapGroup("/api/v1/applications").RequireAuthorization();

        ownerGroup.MapGet("/{applicationId:guid}/attachments", async (
            Guid applicationId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            var ownsApplication = await db.Applications.AnyAsync(x => x.Id == applicationId && x.UserId == userId, ct);
            if (!ownsApplication) return Results.NotFound();
            var documents = await db.ApplicationAttachments.AsNoTracking()
                .Where(x => x.ApplicationId == applicationId)
                .OrderBy(x => x.UploadedAt)
                .Select(x => new
                {
                    x.Id, x.FileName, x.ContentType, x.SizeBytes, x.Sha256Checksum,
                    x.Status, x.UploadedAt, x.ReviewedAt, x.ReviewNote
                }).ToListAsync(ct);
            return Results.Ok(documents);
        }).WithName("ListApplicationAttachments");

        var adminGroup = app.MapGroup("/api/v1/admin/applications").RequireAuthorization()
            .RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        adminGroup.MapPost("/{applicationId:guid}/attachments/{attachmentId:guid}/review", async (
            Guid applicationId, Guid attachmentId, ReviewApplicationAttachmentRequest request,
            ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var reviewerId)) return Results.Unauthorized();
            var validationError = ApplicationAttachmentPolicy.ValidateReview(request.Status, request.Note);
            if (validationError is not null)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["review"] = [validationError] });

            var attachment = await db.ApplicationAttachments.SingleOrDefaultAsync(
                x => x.Id == attachmentId && x.ApplicationId == applicationId, ct);
            if (attachment is null) return Results.NotFound();
            if (!ApplicationAttachmentPolicy.CanTransition(attachment.Status, request.Status))
                return Results.Conflict(new { message = "The document cannot transition from its current review status." });

            attachment.Status = request.Status;
            attachment.ReviewedByUserId = reviewerId;
            attachment.ReviewedAt = DateTimeOffset.UtcNow;
            attachment.ReviewNote = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = reviewerId,
                Action = "application.attachment_reviewed",
                ResourceType = "application_attachment",
                ResourceId = attachment.Id.ToString()
            });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { attachment.Id, attachment.Status, attachment.ReviewedAt, attachment.ReviewNote });
        }).WithName("ReviewApplicationAttachment");

        return app;
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}

public sealed record ReviewApplicationAttachmentRequest(ApplicationAttachmentStatus Status, string? Note);
