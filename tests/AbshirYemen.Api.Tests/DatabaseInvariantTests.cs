using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Applications;
using AbshirYemen.Api.Modules.Identity;
using AbshirYemen.Api.Modules.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class DatabaseInvariantTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=abshir_model_test;Username=test;Password=test")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void Normalized_email_has_a_unique_database_index()
    {
        using var db = CreateContext();

        var user = db.Model.FindEntityType(typeof(AppUser))!;
        var emailIndex = Assert.Single(user.GetIndexes(),
            index => index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(AppUser.NormalizedEmail)]));

        Assert.True(emailIndex.IsUnique);
    }

    [Fact]
    public void Appointment_slots_enforce_unique_start_and_valid_capacity_and_time_window()
    {
        using var db = CreateContext();

        var designTimeModel = db.GetService<IDesignTimeModel>().Model;
        var slot = designTimeModel.FindEntityType(typeof(AppointmentSlot))!;
        var slotIndex = Assert.Single(slot.GetIndexes(),
            index => index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(AppointmentSlot.LocationName), nameof(AppointmentSlot.StartsAt)]));

        Assert.True(slotIndex.IsUnique);

        var constraints = slot.GetCheckConstraints().Select(constraint => constraint.Name).ToHashSet();
        Assert.Contains("CK_AppointmentSlots_ValidWindow", constraints);
        Assert.Contains("CK_AppointmentSlots_ValidCapacity", constraints);
    }

    [Fact]
    public void Application_payload_is_stored_as_postgresql_jsonb()
    {
        using var db = CreateContext();

        var payload = db.Model.FindEntityType(typeof(ServiceApplication))!
            .FindProperty(nameof(ServiceApplication.PayloadJson));

        Assert.Equal("jsonb", payload!.GetColumnType());
    }
}
