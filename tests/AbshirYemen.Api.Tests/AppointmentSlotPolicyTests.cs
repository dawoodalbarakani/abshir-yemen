using AbshirYemen.Api.Modules.Operations;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class AppointmentSlotPolicyTests
{
    [Fact]
    public void Valid_slot_requires_future_window_within_one_year_and_positive_capacity()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.Null(AppointmentSlotPolicy.Validate("مركز صنعاء", now.AddDays(2), now.AddDays(2).AddMinutes(30), 10, 0, now));
        Assert.NotNull(AppointmentSlotPolicy.Validate(" ", now.AddDays(2), now.AddDays(2).AddMinutes(30), 10, 0, now));
        Assert.NotNull(AppointmentSlotPolicy.Validate("مركز", now.AddDays(2), now.AddDays(2), 10, 0, now));
        Assert.NotNull(AppointmentSlotPolicy.Validate("مركز", now.AddDays(2), now.AddDays(2).AddMinutes(30), 0, 0, now));
    }

    [Fact]
    public void Capacity_cannot_be_lower_than_existing_reservations()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.NotNull(AppointmentSlotPolicy.Validate("مركز", now.AddDays(2), now.AddDays(2).AddMinutes(30), 2, 3, now));
        Assert.Null(AppointmentSlotPolicy.Validate("مركز", now.AddDays(2), now.AddDays(2).AddMinutes(30), 3, 3, now));
    }
}
