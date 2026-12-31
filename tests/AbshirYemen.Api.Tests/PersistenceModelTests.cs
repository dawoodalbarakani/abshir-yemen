using AbshirYemen.Api.Infrastructure.Persistence;
using AbshirYemen.Api.Modules.Applications;
using AbshirYemen.Api.Modules.Identity;
using AbshirYemen.Api.Modules.Operations;
using AbshirYemen.Api.Modules.Organizations;
using AbshirYemen.Api.Modules.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class PersistenceModelTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=abshir_model_test;Username=test;Password=test")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void Required_application_references_are_enforced_by_foreign_keys()
    {
        using var db = CreateContext();

        AssertDeleteBehavior<ServiceApplication, AppUser>(db, DeleteBehavior.Restrict);
        AssertDeleteBehavior<ServiceApplication, ServiceDefinition>(db, DeleteBehavior.Restrict);
        AssertDeleteBehavior<ApplicationEvent, ServiceApplication>(db, DeleteBehavior.Cascade);
        AssertDeleteBehavior<ApplicationAttachment, ServiceApplication>(db, DeleteBehavior.Cascade);
    }

    [Fact]
    public void Operational_records_have_explicit_ownership_and_cascade_rules()
    {
        using var db = CreateContext();

        AssertDeleteBehavior<OrganizationMember, Organization>(db, DeleteBehavior.Cascade);
        AssertDeleteBehavior<OrganizationMember, AppUser>(db, DeleteBehavior.Cascade);
        AssertDeleteBehavior<Appointment, AppUser>(db, DeleteBehavior.Restrict);
        AssertDeleteBehavior<Notification, AppUser>(db, DeleteBehavior.Cascade);
        AssertDeleteBehavior<NotificationDeliveryAttempt, Notification>(db, DeleteBehavior.Cascade);
        AssertDeleteBehavior<PaymentEvent, PaymentRecord>(db, DeleteBehavior.Cascade);
        AssertDeleteBehavior<AuditLog, AppUser>(db, DeleteBehavior.SetNull);
    }

    private static void AssertDeleteBehavior<TDependent, TPrincipal>(
        AppDbContext db,
        DeleteBehavior expected)
        where TDependent : class
        where TPrincipal : class
    {
        var entityType = db.Model.FindEntityType(typeof(TDependent));
        Assert.NotNull(entityType);

        var foreignKey = Assert.Single(entityType!.GetForeignKeys(),
            key => key.PrincipalEntityType.ClrType == typeof(TPrincipal));

        Assert.Equal(expected, foreignKey.DeleteBehavior);
    }
}
