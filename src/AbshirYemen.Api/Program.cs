using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Administration;
using AbshirYemen.Api.Modules.Applications;
using AbshirYemen.Api.Modules.Identity;
using AbshirYemen.Api.Modules.Operations;
using AbshirYemen.Api.Modules.Organizations;
using AbshirYemen.Api.Modules.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("ConnectionStrings:DefaultConnection must be configured outside Development.");
    connectionString = "Host=localhost;Port=5432;Database=abshir_yemen;Username=abshir_app;Password=development-only";
}
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddIdentityCore<AppUser>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 10;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.AllowedForNewUsers = true;
})
.AddRoles<IdentityRole<Guid>>()
.AddEntityFrameworkStores<AppDbContext>()
.AddApiEndpoints()
.AddDefaultTokenProviders()
.AddSignInManager();

builder.Services.AddAuthentication(IdentityConstants.BearerScheme).AddBearerToken(IdentityConstants.BearerScheme);
builder.Services.AddAuthorization();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("identity", limiter =>
    {
        limiter.PermitLimit = 10;
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.QueueLimit = 0;
        limiter.AutoReplenishment = true;
    });
});
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddScoped<IPaymentGateway, SandboxPaymentGateway>();
builder.Services.AddSingleton<IApplicationFileStorage, LocalApplicationFileStorage>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
{
    if (allowedOrigins.Length > 0)
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    }
}));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapGet("/health/ready", async (AppDbContext db, ILogger<Program> logger, CancellationToken ct) =>
{
    try
    {
        if (await db.Database.CanConnectAsync(ct))
            return Results.Ok(new { status = "ready", database = "available" });
    }
    catch (Exception exception)
    {
        logger.LogWarning(exception, "Database readiness check failed.");
    }

    return Results.Problem(
        title: "Service not ready",
        detail: "A required database dependency is unavailable.",
        statusCode: StatusCodes.Status503ServiceUnavailable);
}).WithName("GetReadiness");
app.MapGet("/api/v1/platform", () => Results.Ok(new
{
    name = "Abshir Yemen",
    version = "v1",
    status = "operational",
    serviceModel = "hybrid",
    api = "ASP.NET Core Web API",
    isGovernmentPlatform = false
})).WithName("GetPlatformInfo");

app.MapGroup("/api/v1/auth").RequireRateLimiting("identity").MapIdentityApi<AppUser>();

var services = app.MapGroup("/api/v1/services").WithTags("Services");
services.MapGet("/", async (AppDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Services.AsNoTracking().Where(x => x.IsActive)
        .OrderBy(x => x.NameAr)
        .Select(x => new { x.Id, x.Slug, x.NameAr, x.NameEn, x.DescriptionAr, x.DeliveryType, x.ProviderName })
        .ToListAsync(ct)));
services.MapGet("/{slug}", async (string slug, AppDbContext db, CancellationToken ct) =>
{
    var service = await db.Services.AsNoTracking().Where(x => x.IsActive && x.Slug == slug)
        .Select(x => new { x.Id, x.Slug, x.NameAr, x.NameEn, x.DescriptionAr, x.DeliveryType, x.ProviderName })
        .SingleOrDefaultAsync(ct);
    return service is null ? Results.NotFound() : Results.Ok(service);
});
services.MapGet("/{slug}/requirements", async (string slug, AppDbContext db, CancellationToken ct) =>
{
    var serviceId = await db.Services.AsNoTracking().Where(x => x.IsActive && x.Slug == slug).Select(x => (Guid?)x.Id).SingleOrDefaultAsync(ct);
    if (serviceId is null) return Results.NotFound();
    var requirements = await db.ServiceRequirements.AsNoTracking().Where(x => x.ServiceId == serviceId)
        .OrderBy(x => x.SortOrder).Select(x => new { x.Id, x.NameAr, x.DescriptionAr, x.IsRequired, x.AllowedMimeTypes, x.MaxFileSizeBytes })
        .ToListAsync(ct);
    return Results.Ok(requirements);
});

var applications = app.MapGroup("/api/v1/applications").WithTags("Applications").RequireAuthorization();
applications.MapPost("/", async (CreateApplicationRequest request, System.Security.Claims.ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
{
    var userIdValue = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (!Guid.TryParse(userIdValue, out var userId)) return Results.Unauthorized();
    if (request.ServiceId == Guid.Empty || string.IsNullOrWhiteSpace(request.PayloadJson))
        return Results.ValidationProblem(new Dictionary<string, string[]> { ["request"] = ["A service and application payload are required."] });
    try { using var _ = System.Text.Json.JsonDocument.Parse(request.PayloadJson); }
    catch (System.Text.Json.JsonException) { return Results.ValidationProblem(new Dictionary<string, string[]> { ["payloadJson"] = ["Payload must be valid JSON."] }); }

    var service = await db.Services.SingleOrDefaultAsync(x => x.Id == request.ServiceId && x.IsActive, ct);
    if (service is null) return Results.NotFound(new { message = "Active service was not found." });
    var application = new ServiceApplication { UserId = userId, ServiceId = service.Id, PayloadJson = request.PayloadJson, Status = ApplicationStatus.Submitted };
    db.Applications.Add(application);
    db.ApplicationEvents.Add(new ApplicationEvent { ApplicationId = application.Id, ToStatus = ApplicationStatus.Submitted, ActorUserId = userId, Note = "Application submitted" });
    db.AuditLogs.Add(new AuditLog { ActorUserId = userId, Action = "application.submitted", ResourceType = "application", ResourceId = application.Id.ToString() });
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/v1/applications/{application.Id}", new { application.Id, application.ServiceId, application.Status, application.CreatedAt });
});
applications.MapGet("/", async (System.Security.Claims.ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
{
    var userIdValue = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (!Guid.TryParse(userIdValue, out var userId)) return Results.Unauthorized();
    var items = await db.Applications.AsNoTracking().Where(x => x.UserId == userId)
        .OrderByDescending(x => x.CreatedAt)
        .Select(x => new { x.Id, x.ServiceId, x.Status, x.CreatedAt, x.UpdatedAt })
        .ToListAsync(ct);
    return Results.Ok(items);
});
applications.MapGet("/{id:guid}", async (Guid id, System.Security.Claims.ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
{
    var userIdValue = principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    if (!Guid.TryParse(userIdValue, out var userId)) return Results.Unauthorized();
    var item = await db.Applications.AsNoTracking().Where(x => x.Id == id && x.UserId == userId)
        .Select(x => new { x.Id, x.ServiceId, x.Status, x.PayloadJson, x.CreatedAt, x.UpdatedAt })
        .SingleOrDefaultAsync(ct);
    return item is null ? Results.NotFound() : Results.Ok(item);
});

app.MapApplicationAttachmentEndpoints();
app.MapOperationalEndpoints();
app.MapAppointmentSlotEndpoints();
app.MapOrganizationAdministrationEndpoints();
app.MapOrganizationMemberEndpoints();
app.MapOrganizationNotificationEndpoints();
app.MapApplicationStaffEndpoints();
app.MapOrganizationApplicationAttachmentEndpoints();
app.MapAdminEndpoints();

if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.Run();

public sealed record CreateApplicationRequest(Guid ServiceId, string PayloadJson);
public partial class Program { }
