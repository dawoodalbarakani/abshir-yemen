using System.Security.Claims;
using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Organizations;
using Microsoft.EntityFrameworkCore;

namespace AbshirYemen.Api.Modules.Operations;

public static class OrganizationNotificationEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/organizations").RequireAuthorization();

        group.MapPost("/{organizationId:guid}/notifications", async (Guid organizationId, SendOrganizationNotificationRequest request,
            ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId))
                return Results.Unauthorized();
            var actor = await db.OrganizationMembers.AsNoTracking()
                .SingleOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == actorId, ct);
            if (actor is null || !OrganizationPolicy.CanManageMembers(actor.Role)) return Results.NotFound();
            var error = NotificationPolicy.Validate(request.Title, request.Body);
            if (error is not null)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["notification"] = [error] });

            var recipients = await db.OrganizationMembers.AsNoTracking()
                .Where(x => x.OrganizationId == organizationId)
                .Select(x => x.UserId)
                .Take(1001)
                .ToListAsync(ct);
            if (recipients.Count == 0) return Results.Conflict(new { message = "The organization has no members." });
            if (recipients.Count > 1000) return Results.Conflict(new { message = "Organization notifications are limited to 1,000 members per request." });

            var now = DateTimeOffset.UtcNow;
            var notifications = recipients.Select(userId => new Notification
            {
                UserId = userId,
                Channel = "InApp",
                Title = request.Title.Trim(),
                Body = request.Body.Trim(),
                CreatedAt = now
            }).ToList();
            db.Notifications.AddRange(notifications);
            db.NotificationDeliveryAttempts.AddRange(notifications.Select(notification => new NotificationDeliveryAttempt
            {
                NotificationId = notification.Id,
                Channel = "InApp",
                Status = "Delivered",
                AttemptNumber = 1,
                AttemptedAt = now
            }));
            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actorId,
                Action = "organization.notification_broadcast",
                ResourceType = "organization",
                ResourceId = organizationId.ToString()
            });
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { organizationId, recipientCount = notifications.Count, channel = "InApp", createdAt = now });
        });

        return app;
    }
}

public sealed record SendOrganizationNotificationRequest(string Title, string Body);
