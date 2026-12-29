using System.Security.Claims;
using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Applications;
using AbshirYemen.Api.Modules.Operations;
using AbshirYemen.Api.Modules.Services;
using Microsoft.EntityFrameworkCore;

namespace AbshirYemen.Api.Modules.Administration;

public static class AdminEndpoints
{
    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/admin").RequireAuthorization();

        group.MapPost("/services", async (CreateServiceRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Slug) || string.IsNullOrWhiteSpace(request.NameAr) ||
                request.Slug.Length > 100 || request.NameAr.Length > 200)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["service"] = ["A valid slug and Arabic service name are required."] });
            if (!Enum.IsDefined(request.DeliveryType)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["deliveryType"] = ["Unsupported service delivery type."] });
            var slug = request.Slug.Trim().ToLowerInvariant();
            if (await db.Services.AnyAsync(x => x.Slug == slug, ct)) return Results.Conflict(new { message = "Service slug already exists." });
            var service = new ServiceDefinition { Slug = slug, NameAr = request.NameAr.Trim(), NameEn = request.NameEn?.Trim() ?? string.Empty, DescriptionAr = request.DescriptionAr?.Trim() ?? string.Empty, DeliveryType = request.DeliveryType, ProviderName = string.IsNullOrWhiteSpace(request.ProviderName) ? "Abshir Yemen" : request.ProviderName.Trim(), IsActive = request.IsActive };
            db.Services.Add(service);
            db.AuditLogs.Add(new AuditLog { ActorUserId = GetActorId(principal), Action = "service.created", ResourceType = "service", ResourceId = service.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/services/{service.Slug}", service);
        }).RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapPut("/applications/{id:guid}/status", async (Guid id, UpdateApplicationStatusRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();
            var application = await db.Applications.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (application is null) return Results.NotFound();
            if (!Enum.TryParse<ApplicationStatus>(request.Status, true, out var nextStatus) ||
                !ApplicationLifecycle.CanTransition(application.Status, nextStatus))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["The requested application status transition is not allowed."] });
            var previousStatus = application.Status;
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            application.Status = nextStatus;
            application.UpdatedAt = DateTimeOffset.UtcNow;
            db.ApplicationEvents.Add(new ApplicationEvent { ApplicationId = id, FromStatus = previousStatus, ToStatus = nextStatus, ActorUserId = actorId.Value, Note = request.Note });
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "application.status_changed", ResourceType = "application", ResourceId = id.ToString() });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.Ok(new { application.Id, application.Status, application.UpdatedAt });
        }).RequireAuthorization(policy => policy.RequireRole("PlatformAdmin", "ServiceOfficer"));

        group.MapGet("/partners", async (AppDbContext db, CancellationToken ct) =>
            Results.Ok(await db.PartnerIntegrations.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct)))
            .RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapPost("/partners", async (CreatePartnerRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 200)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["A partner name is required."] });
            var partner = new PartnerIntegration { Name = request.Name.Trim(), IntegrationType = string.IsNullOrWhiteSpace(request.IntegrationType) ? "Manual" : request.IntegrationType.Trim(), HasAuthorization = false, IsEnabled = false };
            db.PartnerIntegrations.Add(partner);
            db.AuditLogs.Add(new AuditLog { ActorUserId = GetActorId(principal), Action = "partner.created_disabled", ResourceType = "partner", ResourceId = partner.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/admin/partners/{partner.Id}", partner);
        }).RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapGet("/audit", async (AppDbContext db, CancellationToken ct) =>
            Results.Ok(await db.AuditLogs.AsNoTracking().OrderByDescending(x => x.OccurredAt).Take(200).ToListAsync(ct)))
            .RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        return app;
    }

    private static Guid? GetActorId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}

public sealed record CreateServiceRequest(string Slug, string NameAr, ServiceDeliveryType DeliveryType, string? NameEn = null, string? DescriptionAr = null, string? ProviderName = null, bool IsActive = true);
public sealed record UpdateApplicationStatusRequest(string Status, string? Note = null);
public sealed record CreatePartnerRequest(string Name, string IntegrationType = "Manual");
