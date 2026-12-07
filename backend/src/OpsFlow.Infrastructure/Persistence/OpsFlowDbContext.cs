using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Domain.Common;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence;

public sealed class OpsFlowDbContext : DbContext, IApplicationDbContext
{
    private readonly ICurrentTenantService _currentTenant;
    private readonly IDateTimeProvider _clock;

    public OpsFlowDbContext(
        DbContextOptions<OpsFlowDbContext> options,
        ICurrentTenantService currentTenant,
        IDateTimeProvider clock)
        : base(options)
    {
        _currentTenant = currentTenant;
        _clock = clock;
    }

    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<ServiceCatalog> ServiceCatalogs => Set<ServiceCatalog>();
    public DbSet<ServiceItem> ServiceItems => Set<ServiceItem>();
    public DbSet<DynamicFormDefinition> DynamicFormDefinitions => Set<DynamicFormDefinition>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();
    public DbSet<TicketAttachment> TicketAttachments => Set<TicketAttachment>();
    public DbSet<TicketHistory> TicketHistories => Set<TicketHistory>();
    public DbSet<SLAPolicy> SLAPolicies => Set<SLAPolicy>();
    public DbSet<EscalationRule> EscalationRules => Set<EscalationRule>();
    public DbSet<TicketSLA> TicketSLAs => Set<TicketSLA>();
    public DbSet<SLAEvent> SLAEvents => Set<SLAEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OpsFlowDbContext).Assembly);

        // Soft-delete & organization-level tenant isolation filters
        modelBuilder.Entity<Organization>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Role>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<Permission>().HasQueryFilter(e => !e.IsDeleted);
        modelBuilder.Entity<RolePermission>().HasQueryFilter(e => !e.IsDeleted);

        modelBuilder.Entity<Department>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<Team>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<TeamMember>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<User>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<UserRole>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<RefreshToken>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<AuditLog>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<ServiceCatalog>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<ServiceItem>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<DynamicFormDefinition>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<Ticket>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<Incident>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<ServiceRequest>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<TicketComment>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<TicketAttachment>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<TicketHistory>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<SLAPolicy>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<EscalationRule>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<TicketSLA>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
        modelBuilder.Entity<SLAEvent>().HasQueryFilter(e =>
            !e.IsDeleted && (_currentTenant.OrganizationId == null || e.OrganizationId == _currentTenant.OrganizationId));
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
