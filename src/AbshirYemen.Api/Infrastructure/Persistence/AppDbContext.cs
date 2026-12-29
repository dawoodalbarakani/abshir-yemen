using AbshirYemen.Api.Modules.Applications;
using AbshirYemen.Api.Modules.Identity;
using AbshirYemen.Api.Modules.Operations;
using AbshirYemen.Api.Modules.Organizations;
using AbshirYemen.Api.Modules.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AbshirYemen.Api.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<ServiceDefinition> Services => Set<ServiceDefinition>();
    public DbSet<ServiceRequirement> ServiceRequirements => Set<ServiceRequirement>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();
    public DbSet<ServiceApplication> Applications => Set<ServiceApplication>();
    public DbSet<ApplicationEvent> ApplicationEvents => Set<ApplicationEvent>();
    public DbSet<ApplicationAttachment> ApplicationAttachments => Set<ApplicationAttachment>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<AppointmentSlot> AppointmentSlots => Set<AppointmentSlot>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationDeliveryAttempt> NotificationDeliveryAttempts => Set<NotificationDeliveryAttempt>();
    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();
    public DbSet<PaymentEvent> PaymentEvents => Set<PaymentEvent>();
    public DbSet<PartnerIntegration> PartnerIntegrations => Set<PartnerIntegration>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ServiceCategory>().HasIndex(x => x.Slug).IsUnique();
        builder.Entity<ServiceDefinition>().HasIndex(x => x.Slug).IsUnique();
        builder.Entity<ServiceDefinition>().Property(x => x.DeliveryType).HasConversion<string>();
        builder.Entity<ServiceDefinition>().Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        builder.Entity<ServiceRequirement>().Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        builder.Entity<ServiceRequirement>().HasIndex(x => new { x.ServiceId, x.SortOrder });
        builder.Entity<Organization>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Entity<OrganizationMember>().HasIndex(x => new { x.OrganizationId, x.UserId }).IsUnique();
        builder.Entity<ServiceApplication>().Property(x => x.Status).HasConversion<string>();
        builder.Entity<ServiceApplication>().HasIndex(x => new { x.UserId, x.CreatedAt });
        builder.Entity<ApplicationEvent>().Property(x => x.FromStatus).HasConversion<string>();
        builder.Entity<ApplicationEvent>().Property(x => x.ToStatus).HasConversion<string>();
        builder.Entity<ApplicationAttachment>().HasIndex(x => x.ApplicationId);
        builder.Entity<AppointmentSlot>().HasIndex(x => new { x.LocationName, x.StartsAt });
        builder.Entity<PaymentRecord>().HasIndex(x => x.ApplicationId);
        builder.Entity<PaymentEvent>().HasIndex(x => new { x.PaymentId, x.OccurredAt });
        builder.Entity<AuditLog>().HasIndex(x => new { x.ResourceType, x.ResourceId, x.OccurredAt });
    }
}
