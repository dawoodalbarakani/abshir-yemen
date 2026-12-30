using System.Security.Claims;
using System.Security.Cryptography;
using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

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
            if (!await db.Applications.AnyAsync(x => x.Id == applicationId && x.UserId == userId, ct))
                return Results.NotFound();
            var documents = await db.ApplicationAttachments.AsNoTracking()
                .Where(x => x.ApplicationId == applicationId)
                .OrderBy(x => x.UploadedAt)
                .Select(x => new { x.Id, x.FileName, x.ContentType, x.SizeBytes, x.Sha256Checksum, x.Status, x.UploadedAt, x.ReviewedAt, x.ReviewNote })
                .ToListAsync(ct);
            return Results.Ok(documents);
        }).WithName("ListApplicationAttachments");

        ownerGroup.MapPost("/{applicationId:guid}/attachments", async (
            Guid applicationId, IFormFile file, ClaimsPrincipal principal, AppDbContext db,
            IApplicationFileStorage storage, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            if (!await db.Applications.AnyAsync(x => x.Id == applicationId && x.UserId == userId, ct))
                return Results.NotFound();

            var validationError = ApplicationAttachmentUploadPolicy.ValidateMetadata(file.FileName, file.ContentType, file.Length);
            if (validationError is not null)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = [validationError] });

            await using var input = file.OpenReadStream();
            var header = new byte[8];
            var headerLength = await input.ReadAsync(header.AsMemory(), ct);
            if (!ApplicationAttachmentUploadPolicy.HasValidSignature(file.ContentType, header.AsSpan(0, headerLength)))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = ["File content does not match its declared type."] });

            input.Position = 0;
            string checksum;
            using (var sha256 = SHA256.Create())
                checksum = Convert.ToHexString(await sha256.ComputeHashAsync(input, ct)).ToLowerInvariant();
            input.Position = 0;

            var storageKey = Guid.NewGuid().ToString("N");
            try
            {
                await storage.SaveAsync(storageKey, input, ct);
                var safeFileName = Path.GetFileName(file.FileName.Replace('\\', '/'));
                var attachment = new ApplicationAttachment
                {
                    ApplicationId = applicationId,
                    UploadedByUserId = userId,
                    FileName = safeFileName,
                    ContentType = file.ContentType.ToLowerInvariant(),
                    SizeBytes = file.Length,
                    StorageKey = storageKey,
                    Sha256Checksum = checksum
                };
                db.ApplicationAttachments.Add(attachment);
                db.AuditLogs.Add(new AuditLog
                {
                    ActorUserId = userId,
                    Action = "application.attachment_uploaded",
                    ResourceType = "application_attachment",
                    ResourceId = attachment.Id.ToString()
                });
                await db.SaveChangesAsync(ct);
                return Results.Created($"/api/v1/applications/{applicationId}/attachments/{attachment.Id}",
                    new { attachment.Id, attachment.FileName, attachment.ContentType, attachment.SizeBytes, attachment.Sha256Checksum, attachment.Status });
            }
            catch
            {
                await storage.DeleteAsync(storageKey, CancellationToken.None);
                throw;
            }
        }).DisableAntiforgery().WithMetadata(new RequestSizeLimitAttribute(11 * 1024 * 1024)).WithName("UploadApplicationAttachment");

        ownerGroup.MapGet("/{applicationId:guid}/attachments/{attachmentId:guid}/content", async (
            Guid applicationId, Guid attachmentId, ClaimsPrincipal principal, AppDbContext db,
            IApplicationFileStorage storage, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            if (!await db.Applications.AnyAsync(x => x.Id == applicationId && x.UserId == userId, ct))
                return Results.NotFound();
            var attachment = await db.ApplicationAttachments.AsNoTracking()
                .Where(x => x.Id == attachmentId && x.ApplicationId == applicationId)
                .Select(x => new { x.StorageKey, x.FileName, x.ContentType })
                .SingleOrDefaultAsync(ct);
            if (attachment is null) return Results.NotFound();
            var stream = await storage.OpenReadAsync(attachment.StorageKey, ct);
            return stream is null ? Results.NotFound() : Results.File(stream, attachment.ContentType, attachment.FileName);
        }).WithName("DownloadApplicationAttachment");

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
            db.AuditLogs.Add(new AuditLog { ActorUserId = reviewerId, Action = "application.attachment_reviewed", ResourceType = "application_attachment", ResourceId = attachment.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { attachment.Id, attachment.Status, attachment.ReviewedAt, attachment.ReviewNote });
        }).WithName("ReviewApplicationAttachment");

        return app;
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}

public sealed record ReviewApplicationAttachmentRequest(ApplicationAttachmentStatus Status, string? Note);
