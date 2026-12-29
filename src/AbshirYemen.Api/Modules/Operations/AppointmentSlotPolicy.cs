namespace AbshirYemen.Api.Modules.Operations;

public static class AppointmentSlotPolicy
{
    public static string? Validate(
        string? locationName,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        int capacity,
        int reservedCount,
        DateTimeOffset? now = null)
    {
        var current = now ?? DateTimeOffset.UtcNow;
        if (string.IsNullOrWhiteSpace(locationName) || locationName.Trim().Length > 200)
            return "Location name is required and must not exceed 200 characters.";
        if (startsAt <= current || startsAt > current.AddYears(1) || endsAt <= startsAt)
            return "The slot must have a valid future time window within one year.";
        if (capacity < 1 || capacity > 10000 || reservedCount < 0 || reservedCount > capacity)
            return "Capacity must be between 1 and 10,000 and cannot be below existing reservations.";
        return null;
    }
}
