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
    public DbSet<ApplicationAssignment> ApplicationAssignments => Set<ApplicationAssignment>();
    public DbSet<ApplicationAssignmentHistory> ApplicationAssignmentHistory => Set<ApplicationAssignmentHistory>();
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

        builder.Entity<AppUser>().HasIndex(x => x.NormalizedEmail).IsUnique();

        builder.Entity<ServiceCategory>().HasIndex(x => x.Slug).IsUnique();
        builder.Entity<ServiceCategory>().Property(x => x.NameAr).HasMaxLength(200).IsRequired();

        builder.Entity<ServiceDefinition>().HasIndex(x => x.Slug).IsUnique();
        builder.Entity<ServiceDefinition>().Property(x => x.DeliveryType).HasConversion<string>();
        builder.Entity<ServiceDefinition>().Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        builder.Entity<ServiceDefinition>().HasOne<Organization>().WithMany().HasForeignKey(x => x.ProviderOrganizationId).OnDelete(DeleteBehavior.SetNull);
        builder.Entity<ServiceDefinition>()
            .HasOne<ServiceCategory>().WithMany().HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<ServiceRequirement>().Property(x => x.NameAr).HasMaxLength(200).IsRequired();
        builder.Entity<ServiceRequirement>().HasIndex(x => new { x.ServiceId, x.SortOrder });
        builder.Entity<ServiceRequirement>()
            .HasOne<ServiceDefinition>().WithMany().HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Organization>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Entity<OrganizationMember>().HasIndex(x => new { x.OrganizationId, x.UserId }).IsUnique();
        builder.Entity<OrganizationMember>()
            .HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<OrganizationMember>()
            .HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ServiceApplication>().Property(x => x.Status).HasConversion<string>();
        builder.Entity<ApplicationAssignment>().HasIndex(x => x.ApplicationId).IsUnique();
        builder.Entity<ApplicationAssignment>().HasIndex(x => new { x.OrganizationId, x.AssignedToUserId, x.AssignedAt });
        builder.Entity<ApplicationAssignment>().Property(x => x.Note).HasMaxLength(1000);
        builder.Entity<ApplicationAssignment>().HasOne<ServiceApplication>().WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ApplicationAssignment>().HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ApplicationAssignment>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ApplicationAssignment>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.AssignedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ApplicationAssignmentHistory>().HasIndex(x => new { x.ApplicationId, x.AssignedAt });
        builder.Entity<ApplicationAssignmentHistory>().HasIndex(x => new { x.OrganizationId, x.AssignedToUserId, x.AssignedAt });
        builder.Entity<ApplicationAssignmentHistory>().Property(x => x.Action).HasMaxLength(30).IsRequired();
        builder.Entity<ApplicationAssignmentHistory>().Property(x => x.Note).HasMaxLength(1000);
        builder.Entity<ApplicationAssignmentHistory>().HasOne<ServiceApplication>().WithMany().HasForeignKey(x => x.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ApplicationAssignmentHistory>().HasOne<Organization>().WithMany().HasForeignKey(x => x.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ApplicationAssignmentHistory>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.PreviousAssignedToUserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ApplicationAssignmentHistory>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ApplicationAssignmentHistory>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.AssignedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ServiceApplication>().Property(x => x.PayloadJson).HasColumnType("jsonb");
        builder.Entity<ServiceApplication>().HasIndex(x => new { x.UserId, x.CreatedAt });
        builder.Entity<ServiceApplication>()
            .HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ServiceApplication>()
            .HasOne<ServiceDefinition>().WithMany().HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ApplicationEvent>().Property(x => x.FromStatus).HasConversion<string>();
        builder.Entity<ApplicationEvent>().Property(x => x.ToStatus).HasConversion<string>();
        builder.Entity<ApplicationEvent>()
            .HasOne<ServiceApplication>().WithMany().HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ApplicationEvent>()
            .HasOne<AppUser>().WithMany().HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ApplicationAttachment>().Property(x => x.Status).HasConversion<string>();
        builder.Entity<ApplicationAttachment>().Property(x => x.FileName).HasMaxLength(255).IsRequired();
        builder.Entity<ApplicationAttachment>().Property(x => x.ContentType).HasMaxLength(150).IsRequired();
        builder.Entity<ApplicationAttachment>().Property(x => x.StorageKey).HasMaxLength(512).IsRequired();
        builder.Entity<ApplicationAttachment>().Property(x => x.Sha256Checksum).HasMaxLength(64);
        builder.Entity<ApplicationAttachment>().Property(x => x.ReviewNote).HasMaxLength(1000);
        builder.Entity<ApplicationAttachment>().HasIndex(x => new { x.ApplicationId, x.UploadedAt });
        builder.Entity<ApplicationAttachment>().HasIndex(x => x.Status);
        builder.Entity<ApplicationAttachment>()
            .HasOne<AppUser>().WithMany().HasForeignKey(x => x.ReviewedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.Entity<ApplicationAttachment>()
            .HasOne<ServiceApplication>().WithMany().HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ApplicationAttachment>()
            .HasOne<AppUser>().WithMany().HasForeignKey(x => x.UploadedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>().HasIndex(x => new { x.UserId, x.StartsAt });
        builder.Entity<Appointment>()
            .HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Appointment>()
            .HasOne<ServiceApplication>().WithMany().HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.Entity<Appointment>()
            .HasOne<AppointmentSlot>().WithMany().HasForeignKey(x => x.AppointmentSlotId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Appointment>().HasIndex(x => x.AppointmentSlotId);
        builder.Entity<AppointmentSlot>()
            .HasIndex(x => new { x.LocationName, x.StartsAt }).IsUnique();
        builder.Entity<AppointmentSlot>().ToTable(table =>
        {
            table.HasCheckConstraint("CK_AppointmentSlots_ValidWindow", "\"StartsAt\" < \"EndsAt\"");
            table.HasCheckConstraint("CK_AppointmentSlots_ValidCapacity",
                "\"Capacity\" > 0 AND \"ReservedCount\" >= 0 AND \"ReservedCount\" <= \"Capacity\"");
        });

        builder.Entity<Notification>().HasIndex(x => new { x.UserId, x.CreatedAt });
        builder.Entity<Notification>()
            .HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<NotificationDeliveryAttempt>()
            .HasOne<Notification>().WithMany().HasForeignKey(x => x.NotificationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<PaymentRecord>().HasIndex(x => x.ApplicationId);
        builder.Entity<PaymentRecord>().HasIndex(x => new { x.UserId, x.CreatedAt });
        builder.Entity<PaymentRecord>()
            .HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<PaymentRecord>()
            .HasOne<ServiceApplication>().WithMany().HasForeignKey(x => x.ApplicationId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.Entity<PaymentEvent>().HasIndex(x => new { x.PaymentId, x.OccurredAt });
        builder.Entity<PaymentEvent>()
            .HasOne<PaymentRecord>().WithMany().HasForeignKey(x => x.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<AuditLog>().HasIndex(x => new { x.ResourceType, x.ResourceId, x.OccurredAt });
        builder.Entity<AuditLog>()
            .HasOne<AppUser>().WithMany().HasForeignKey(x => x.ActorUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
