using Microsoft.EntityFrameworkCore;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Organization> Organizations { get; }
    DbSet<Department> Departments { get; }
    DbSet<Team> Teams { get; }
    DbSet<TeamMember> TeamMembers { get; }
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<Permission> Permissions { get; }
    DbSet<UserRole> UserRoles { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<ServiceCatalog> ServiceCatalogs { get; }
    DbSet<ServiceItem> ServiceItems { get; }
    DbSet<DynamicFormDefinition> DynamicFormDefinitions { get; }
    DbSet<Ticket> Tickets { get; }
    DbSet<Incident> Incidents { get; }
    DbSet<ServiceRequest> ServiceRequests { get; }
    DbSet<TicketComment> TicketComments { get; }
    DbSet<TicketAttachment> TicketAttachments { get; }
    DbSet<TicketHistory> TicketHistories { get; }
    DbSet<SLAPolicy> SLAPolicies { get; }
    DbSet<EscalationRule> EscalationRules { get; }
    DbSet<TicketSLA> TicketSLAs { get; }
    DbSet<SLAEvent> SLAEvents { get; }
    DbSet<Workflow> Workflows { get; }
    DbSet<WorkflowStep> WorkflowSteps { get; }
    DbSet<WorkflowCondition> WorkflowConditions { get; }
    DbSet<WorkflowAction> WorkflowActions { get; }
    DbSet<WorkflowExecution> WorkflowExecutions { get; }
    DbSet<WorkflowExecutionLog> WorkflowExecutionLogs { get; }
    DbSet<ApprovalRequest> ApprovalRequests { get; }
    DbSet<ApprovalDecision> ApprovalDecisions { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<KnowledgeArticle> KnowledgeArticles { get; }
    DbSet<KnowledgeDocument> KnowledgeDocuments { get; }
    DbSet<DocumentChunk> DocumentChunks { get; }
    DbSet<AiExecutionLog> AiExecutionLogs { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
