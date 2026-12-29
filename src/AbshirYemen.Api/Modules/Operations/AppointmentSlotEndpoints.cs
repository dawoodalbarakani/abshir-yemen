using System.Security.Claims;
using AbshirYemen.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace AbshirYemen.Api.Modules.Operations;

public static class AppointmentSlotEndpoints
{
    public static IEndpointRouteBuilder MapAppointmentSlotEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/v1/appointment-slots", async (DateTimeOffset? from, DateTimeOffset? to, AppDbContext db, CancellationToken ct) =>
        {
            var now = DateTimeOffset.UtcNow;
            var start = from ?? now;
            var end = to ?? now.AddDays(30);
            if (end <= start || end > now.AddYears(1))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["range"] = ["Provide a valid search window within one year."] });
            var slots = await db.AppointmentSlots.AsNoTracking()
                .Where(x => x.IsOpen && x.StartsAt >= start && x.StartsAt < end && x.ReservedCount < x.Capacity)
                .OrderBy(x => x.StartsAt)
                .Select(x => new { x.Id, x.LocationName, x.StartsAt, x.EndsAt, x.Capacity, x.ReservedCount, Available = x.Capacity - x.ReservedCount })
                .ToListAsync(ct);
            return Results.Ok(slots);
        }).RequireAuthorization();

        var admin = app.MapGroup("/api/v1/admin/appointment-slots")
            .RequireAuthorization(new AuthorizeAttribute { Roles = "PlatformAdmin,ServiceOfficer" });

        admin.MapPost("/", async (CreateAppointmentSlotRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var actorId)) return Results.Unauthorized();
            var error = AppointmentSlotPolicy.Validate(request.LocationName, request.StartsAt, request.EndsAt, request.Capacity, 0);
            if (error is not null) return Validation(error);
            var slot = new AppointmentSlot
            {
                LocationName = request.LocationName.Trim(),
                StartsAt = request.StartsAt,
                EndsAt = request.EndsAt,
                Capacity = request.Capacity,
                IsOpen = request.IsOpen
            };
            db.AppointmentSlots.Add(slot);
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "appointment_slot.created", ResourceType = "appointment_slot", ResourceId = slot.Id.ToString() });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException) { return Results.Conflict(new { message = "A slot already exists for this location and start time." }); }
            return Results.Created($"/api/v1/admin/appointment-slots/{slot.Id}", ToResponse(slot));
        });

        admin.MapPut("/{slotId:guid}", async (Guid slotId, UpdateAppointmentSlotRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var actorId)) return Results.Unauthorized();
            var slot = await db.AppointmentSlots.SingleOrDefaultAsync(x => x.Id == slotId, ct);
            if (slot is null) return Results.NotFound();
            if (slot.ReservedCount > 0 &&
                (slot.LocationName != request.LocationName.Trim() || slot.StartsAt != request.StartsAt))
                return Results.Conflict(new { message = "A slot with existing reservations cannot change its location or start time." });
            var error = AppointmentSlotPolicy.Validate(request.LocationName, request.StartsAt, request.EndsAt, request.Capacity, slot.ReservedCount);
            if (error is not null) return Validation(error);
            slot.LocationName = request.LocationName.Trim();
            slot.StartsAt = request.StartsAt;
            slot.EndsAt = request.EndsAt;
            slot.Capacity = request.Capacity;
            slot.IsOpen = request.IsOpen;
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "appointment_slot.updated", ResourceType = "appointment_slot", ResourceId = slot.Id.ToString() });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException) { return Results.Conflict(new { message = "The updated slot conflicts with an existing slot." }); }
            return Results.Ok(ToResponse(slot));
        });

        admin.MapDelete("/{slotId:guid}", async (Guid slotId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var actorId)) return Results.Unauthorized();
            var slot = await db.AppointmentSlots.SingleOrDefaultAsync(x => x.Id == slotId, ct);
            if (slot is null) return Results.NotFound();
            if (slot.ReservedCount > 0) return Results.Conflict(new { message = "A slot with reservations cannot be deleted; close it instead." });
            db.AppointmentSlots.Remove(slot);
            db.AuditLogs.Add(new AuditLog { ActorUserId = actorId, Action = "appointment_slot.deleted", ResourceType = "appointment_slot", ResourceId = slot.Id.ToString() });
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        app.MapPost("/api/v1/appointments/book", async (BookAppointmentSlotRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var slot = await db.AppointmentSlots.AsNoTracking().SingleOrDefaultAsync(x => x.Id == request.SlotId, ct);
            if (slot is null) return Results.NotFound(new { message = "Appointment slot was not found." });
            if (!slot.IsOpen || slot.StartsAt <= DateTimeOffset.UtcNow || slot.ReservedCount >= slot.Capacity)
                return Results.Conflict(new { message = "The appointment slot is closed or fully booked." });
            if (request.ApplicationId is Guid applicationId &&
                !await db.Applications.AnyAsync(x => x.Id == applicationId && x.UserId == userId, ct))
                return Results.NotFound(new { message = "Application was not found." });

            var reserved = await db.AppointmentSlots
                .Where(x => x.Id == request.SlotId && x.IsOpen && x.StartsAt > DateTimeOffset.UtcNow && x.ReservedCount < x.Capacity)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ReservedCount, x => x.ReservedCount + 1), ct);
            if (reserved != 1) return Results.Conflict(new { message = "The appointment slot was just booked by another user." });

            var appointment = new Appointment
            {
                UserId = userId,
                ApplicationId = request.ApplicationId,
                AppointmentSlotId = slot.Id,
                LocationName = slot.LocationName,
                StartsAt = slot.StartsAt,
                Status = "Booked"
            };
            db.Appointments.Add(appointment);
            db.AuditLogs.Add(new AuditLog { ActorUserId = userId, Action = "appointment.booked", ResourceType = "appointment", ResourceId = appointment.Id.ToString() });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.Created($"/api/v1/appointments/{appointment.Id}", new { appointment.Id, appointment.LocationName, appointment.StartsAt, appointment.Status });
        }).RequireAuthorization();

        app.MapPost("/api/v1/appointments/{appointmentId:guid}/cancel", async (Guid appointmentId, ClaimsPrincipal principal, AppDbContext db, CancellationToken ct) =>
        {
            if (!TryGetUserId(principal, out var userId)) return Results.Unauthorized();
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var appointment = await db.Appointments.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == appointmentId && x.UserId == userId, ct);
            if (appointment is null) return Results.NotFound();
            if (appointment.Status is not ("Booked" or "Requested"))
                return Results.Conflict(new { message = "Only booked or requested appointments can be cancelled." });

            var changed = await db.Appointments
                .Where(x => x.Id == appointmentId && x.UserId == userId && x.Status == appointment.Status)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, "Cancelled"), ct);
            if (changed != 1) return Results.Conflict(new { message = "The appointment has already changed." });

            if (appointment.Status == "Booked")
            {
                var released = await db.AppointmentSlots
                    .Where(x => x.Id == appointment.AppointmentSlotId && x.ReservedCount > 0)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.ReservedCount, x => x.ReservedCount - 1), ct);
                if (released != 1) return Results.Conflict(new { message = "The slot reservation could not be released safely." });
            }
            db.AuditLogs.Add(new AuditLog { ActorUserId = userId, Action = "appointment.cancelled", ResourceType = "appointment", ResourceId = appointmentId.ToString() });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization();

        return app;
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    private static IResult Validation(string error) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["appointmentSlot"] = [error] });

    private static object ToResponse(AppointmentSlot slot) =>
        new { slot.Id, slot.LocationName, slot.StartsAt, slot.EndsAt, slot.Capacity, slot.ReservedCount, slot.IsOpen };

}

public sealed record CreateAppointmentSlotRequest(string LocationName, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity, bool IsOpen = true);
public sealed record UpdateAppointmentSlotRequest(string LocationName, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity, bool IsOpen);
public sealed record BookAppointmentSlotRequest(Guid SlotId, Guid? ApplicationId = null);
