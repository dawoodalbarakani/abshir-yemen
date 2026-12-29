using System.Security.Claims;
using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Applications;
using Microsoft.EntityFrameworkCore;

namespace AbshirYemen.Api.Modules.Operations;

public static class OperationalEndpoints
{
    public static IEndpointRouteBuilder MapOperationalEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1").RequireAuthorization();

        group.MapGet("/organizations", async (ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            var organizations = await db.OrganizationMembers.AsNoTracking()
                .Where(x => x.UserId == userId)
                .Join(db.Organizations, member => member.OrganizationId, organization => organization.Id,
                    (member, organization) => new { organization.Id, organization.Name, member.Role, organization.IsActive })
                .ToListAsync(ct);
            return Results.Ok(organizations);
        });

        group.MapGet("/appointments", async (ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            var items = await db.Appointments.AsNoTracking().Where(x => x.UserId == userId)
                .OrderBy(x => x.StartsAt).ToListAsync(ct);
            return Results.Ok(items);
        });

        group.MapPost("/appointments", async (CreateAppointmentRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            if (string.IsNullOrWhiteSpace(request.LocationName) || request.LocationName.Length > 200 ||
                request.StartsAt <= DateTimeOffset.UtcNow || request.StartsAt > DateTimeOffset.UtcNow.AddYears(1))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["appointment"] = ["Provide a location and a future appointment within one year."] });
            if (request.ApplicationId is Guid applicationId &&
                !await db.Applications.AnyAsync(x => x.Id == applicationId && x.UserId == userId, ct))
                return Results.NotFound(new { message = "Application was not found." });
            var appointment = new Appointment { UserId = userId, ApplicationId = request.ApplicationId, LocationName = request.LocationName.Trim(), StartsAt = request.StartsAt };
            db.Appointments.Add(appointment);
            db.AuditLogs.Add(new AuditLog { ActorUserId = userId, Action = "appointment.requested", ResourceType = "appointment", ResourceId = appointment.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/appointments/{appointment.Id}", appointment);
        });

        group.MapGet("/notifications", async (ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            var items = await db.Notifications.AsNoTracking().Where(x => x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync(ct);
            return Results.Ok(items);
        });

        group.MapPost("/notifications/{id:guid}/read", async (Guid id, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            var item = await db.Notifications.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
            if (item is null) return Results.NotFound();
            item.ReadAt ??= DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        group.MapPost("/payments/sandbox", async (CreateSandboxPaymentRequest request, ClaimsPrincipal principal, AppDbContext db, IPaymentGateway gateway, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            if (request.Amount <= 0 || request.Amount > 1_000_000 || request.Currency != "YER")
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["amount"] = ["Sandbox payments require a positive amount up to 1,000,000 YER."] });
            if (request.ApplicationId is Guid applicationId &&
                !await db.Applications.AnyAsync(x => x.Id == applicationId && x.UserId == userId, ct))
                return Results.NotFound(new { message = "Application was not found." });
            var payment = new PaymentRecord { UserId = userId, ApplicationId = request.ApplicationId, Amount = request.Amount, Currency = request.Currency };
            var result = await gateway.InitiateAsync(payment.Id, payment.Amount, payment.Currency, ct);
            payment.Status = result.Status;
            payment.ProviderReference = result.ProviderReference;
            db.Payments.Add(payment);
            db.AuditLogs.Add(new AuditLog { ActorUserId = userId, Action = "payment.sandbox_initiated", ResourceType = "payment", ResourceId = payment.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/v1/payments/{payment.Id}", new { payment.Id, payment.Amount, payment.Currency, payment.Status, payment.Provider, payment.ProviderReference });
        });

        return app;
    }

    internal static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
}

public sealed record CreateAppointmentRequest(string LocationName, DateTimeOffset StartsAt, Guid? ApplicationId);
public sealed record CreateSandboxPaymentRequest(decimal Amount, string Currency = "YER", Guid? ApplicationId = null);
