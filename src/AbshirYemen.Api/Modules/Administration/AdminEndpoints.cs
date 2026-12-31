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

        group.MapGet("/service-categories", async (AppDbContext db, CancellationToken ct) =>
            Results.Ok(await db.ServiceCategories.AsNoTracking()
                .OrderBy(x => x.SortOrder).ThenBy(x => x.NameAr).ToListAsync(ct)))
            .RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapPost("/service-categories", async (
            CreateServiceCategoryRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();

            if (!ServiceCatalogPolicy.TryNormalizeSlug(request.Slug, out var slug))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["slug"] = ["Slug must use lowercase English letters, numbers and single hyphens."] });

            var validationError = ServiceCatalogPolicy.ValidateCategory(request.NameAr, request.SortOrder);
            if (validationError is not null)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["category"] = [validationError] });

            if (await db.ServiceCategories.AnyAsync(x => x.Slug == slug, ct))
                return Results.Conflict(new { message = "Category slug already exists." });

            var category = new ServiceCategory
            {
                Slug = slug,
                NameAr = request.NameAr.Trim(),
                SortOrder = request.SortOrder,
                IsActive = request.IsActive
            };

            db.ServiceCategories.Add(category);
            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actorId,
                Action = "service_category.created",
                ResourceType = "service_category",
                ResourceId = category.Id.ToString()
            });
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/v1/admin/service-categories/{category.Id}", category);
        }).RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapPut("/service-categories/{id:guid}", async (
            Guid id,
            UpdateServiceCategoryRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();

            var category = await db.ServiceCategories.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (category is null) return Results.NotFound();

            if (!ServiceCatalogPolicy.TryNormalizeSlug(request.Slug, out var slug))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["slug"] = ["Slug must use lowercase English letters, numbers and single hyphens."] });

            var validationError = ServiceCatalogPolicy.ValidateCategory(request.NameAr, request.SortOrder);
            if (validationError is not null)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["category"] = [validationError] });

            if (await db.ServiceCategories.AnyAsync(x => x.Id != id && x.Slug == slug, ct))
                return Results.Conflict(new { message = "Category slug already exists." });

            category.Slug = slug;
            category.NameAr = request.NameAr.Trim();
            category.SortOrder = request.SortOrder;
            category.IsActive = request.IsActive;

            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actorId,
                Action = "service_category.updated",
                ResourceType = "service_category",
                ResourceId = category.Id.ToString()
            });
            await db.SaveChangesAsync(ct);

            return Results.Ok(category);
        }).RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapGet("/services/{serviceId:guid}/requirements", async (
            Guid serviceId,
            AppDbContext db,
            CancellationToken ct) =>
        {
            if (!await db.Services.AnyAsync(x => x.Id == serviceId, ct))
                return Results.NotFound();

            var requirements = await db.ServiceRequirements.AsNoTracking()
                .Where(x => x.ServiceId == serviceId)
                .OrderBy(x => x.SortOrder).ThenBy(x => x.NameAr)
                .ToListAsync(ct);
            return Results.Ok(requirements);
        }).RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapPost("/services/{serviceId:guid}/requirements", async (
            Guid serviceId,
            CreateServiceRequirementRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();

            if (!await db.Services.AnyAsync(x => x.Id == serviceId, ct))
                return Results.NotFound(new { message = "Service was not found." });

            var validationError = ServiceCatalogPolicy.ValidateRequirement(
                request.NameAr, request.DescriptionAr, request.AllowedMimeTypes,
                request.MaxFileSizeBytes, request.SortOrder);
            if (validationError is not null)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["requirement"] = [validationError] });

            var requirement = new ServiceRequirement
            {
                ServiceId = serviceId,
                NameAr = request.NameAr.Trim(),
                DescriptionAr = request.DescriptionAr?.Trim() ?? string.Empty,
                IsRequired = request.IsRequired,
                AllowedMimeTypes = NormalizeMimeTypes(request.AllowedMimeTypes),
                MaxFileSizeBytes = request.MaxFileSizeBytes,
                SortOrder = request.SortOrder
            };

            db.ServiceRequirements.Add(requirement);
            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actorId,
                Action = "service_requirement.created",
                ResourceType = "service_requirement",
                ResourceId = requirement.Id.ToString()
            });
            await db.SaveChangesAsync(ct);

            return Results.Created($"/api/v1/admin/services/{serviceId}/requirements/{requirement.Id}", requirement);
        }).RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapPut("/services/{serviceId:guid}/requirements/{requirementId:guid}", async (
            Guid serviceId,
            Guid requirementId,
            UpdateServiceRequirementRequest request,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();

            var requirement = await db.ServiceRequirements.SingleOrDefaultAsync(
                x => x.Id == requirementId && x.ServiceId == serviceId, ct);
            if (requirement is null) return Results.NotFound();

            var validationError = ServiceCatalogPolicy.ValidateRequirement(
                request.NameAr, request.DescriptionAr, request.AllowedMimeTypes,
                request.MaxFileSizeBytes, request.SortOrder);
            if (validationError is not null)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["requirement"] = [validationError] });

            requirement.NameAr = request.NameAr.Trim();
            requirement.DescriptionAr = request.DescriptionAr?.Trim() ?? string.Empty;
            requirement.IsRequired = request.IsRequired;
            requirement.AllowedMimeTypes = NormalizeMimeTypes(request.AllowedMimeTypes);
            requirement.MaxFileSizeBytes = request.MaxFileSizeBytes;
            requirement.SortOrder = request.SortOrder;

            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actorId,
                Action = "service_requirement.updated",
                ResourceType = "service_requirement",
                ResourceId = requirement.Id.ToString()
            });
            await db.SaveChangesAsync(ct);

            return Results.Ok(requirement);
        }).RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapDelete("/services/{serviceId:guid}/requirements/{requirementId:guid}", async (
            Guid serviceId,
            Guid requirementId,
            ClaimsPrincipal principal,
            AppDbContext db,
            CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();

            var requirement = await db.ServiceRequirements.SingleOrDefaultAsync(
                x => x.Id == requirementId && x.ServiceId == serviceId, ct);
            if (requirement is null) return Results.NotFound();

            db.ServiceRequirements.Remove(requirement);
            db.AuditLogs.Add(new AuditLog
            {
                ActorUserId = actorId,
                Action = "service_requirement.deleted",
                ResourceType = "service_requirement",
                ResourceId = requirement.Id.ToString()
            });
            await db.SaveChangesAsync(ct);

            return Results.NoContent();
        }).RequireAuthorization(policy => policy.RequireRole("PlatformAdmin"));

        group.MapPost("/services", async (CreateServiceRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            var actorId = GetActorId(principal);
            if (actorId is null) return Results.Unauthorized();
            if (!ServiceCatalogPolicy.TryNormalizeSlug(request.Slug, out var slug) ||
                string.IsNullOrWhiteSpace(request.NameAr) || request.NameAr.Trim().Length > 200)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["service"] = ["A valid slug and Arabic service name are required."] });
            if (!Enum.IsDefined(request.DeliveryType)) return Results.ValidationProblem(new Dictionary<string, string[]> { ["deliveryType"] = ["Unsupported service delivery type."] });
            if (request.CategoryId is Guid categoryId &&
                !await db.ServiceCategories.AnyAsync(x => x.Id == categoryId && x.IsActive, ct))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["categoryId"] = ["The selected active category was not found."] });
            if (await db.Services.AnyAsync(x => x.Slug == slug, ct)) return Results.Conflict(new { message = "Service slug already exists." });
            var service = new ServiceDefinition { CategoryId = request.CategoryId, Slug = slug, NameAr = request.NameAr.Trim(), NameEn = request.NameEn?.Trim() ?? string.Empty, DescriptionAr = request.DescriptionAr?.Trim() ?? string.Empty, DeliveryType = request.DeliveryType, ProviderName = string.IsNullOrWhiteSpace(request.ProviderName) ? "Abshir Yemen" : request.ProviderName.Trim(), IsActive = request.IsActive };
            db.Services.Add(service);
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "service.created", ResourceType = "service", ResourceId = service.Id.ToString() });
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

    private static string NormalizeMimeTypes(string mimeTypes) =>
        string.Join(',', mimeTypes.Split(',').Select(value => value.Trim()));
}

public sealed record CreateServiceRequest(string Slug, string NameAr, ServiceDeliveryType DeliveryType, string? NameEn = null, string? DescriptionAr = null, string? ProviderName = null, bool IsActive = true, Guid? CategoryId = null);
public sealed record CreateServiceCategoryRequest(string Slug, string NameAr, int SortOrder = 0, bool IsActive = true);
public sealed record UpdateServiceCategoryRequest(string Slug, string NameAr, int SortOrder = 0, bool IsActive = true);
public sealed record CreateServiceRequirementRequest(string NameAr, string? DescriptionAr, string AllowedMimeTypes, long MaxFileSizeBytes, int SortOrder = 0, bool IsRequired = true);
public sealed record UpdateServiceRequirementRequest(string NameAr, string? DescriptionAr, string AllowedMimeTypes, long MaxFileSizeBytes, int SortOrder = 0, bool IsRequired = true);
public sealed record UpdateApplicationStatusRequest(string Status, string? Note = null);
public sealed record CreatePartnerRequest(string Name, string IntegrationType = "Manual");
