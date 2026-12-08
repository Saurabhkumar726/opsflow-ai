using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OpsFlow.Domain.Entities;

namespace OpsFlow.Infrastructure.Persistence.Configurations;

public sealed class WorkflowConfiguration : IEntityTypeConfiguration<Workflow>
{
    public void Configure(EntityTypeBuilder<Workflow> builder)
    {
        builder.ToTable("Workflows");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.TriggerType).IsRequired().HasMaxLength(50);

        builder.HasIndex(x => new { x.OrganizationId, x.TriggerType, x.IsPublished, x.IsActive });
    }
}

public sealed class WorkflowStepConfiguration : IEntityTypeConfiguration<WorkflowStep>
{
    public void Configure(EntityTypeBuilder<WorkflowStep> builder)
    {
        builder.ToTable("WorkflowSteps");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(150);
        builder.Property(x => x.NodeType).IsRequired().HasMaxLength(40);

        builder.HasIndex(x => new { x.WorkflowId, x.StepOrder }).IsUnique();

        builder.HasOne(x => x.Workflow)
            .WithMany(w => w.Steps)
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class WorkflowConditionConfiguration : IEntityTypeConfiguration<WorkflowCondition>
{
    public void Configure(EntityTypeBuilder<WorkflowCondition> builder)
    {
        builder.ToTable("WorkflowConditions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Field).IsRequired().HasMaxLength(60);
        builder.Property(x => x.Operator).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Value).IsRequired().HasMaxLength(300);

        builder.HasOne(x => x.WorkflowStep)
            .WithMany(s => s.Conditions)
            .HasForeignKey(x => x.WorkflowStepId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class WorkflowActionConfiguration : IEntityTypeConfiguration<WorkflowAction>
{
    public void Configure(EntityTypeBuilder<WorkflowAction> builder)
    {
        builder.ToTable("WorkflowActions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.ActionType).IsRequired().HasMaxLength(60);
        builder.Property(x => x.ParametersJson).IsRequired();

        builder.HasOne(x => x.WorkflowStep)
            .WithMany(s => s.Actions)
            .HasForeignKey(x => x.WorkflowStepId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class WorkflowExecutionConfiguration : IEntityTypeConfiguration<WorkflowExecution>
{
    public void Configure(EntityTypeBuilder<WorkflowExecution> builder)
    {
        builder.ToTable("WorkflowExecutions");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.TriggerType).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Status).IsRequired().HasMaxLength(30);
        builder.Property(x => x.ErrorMessage).HasMaxLength(1000);

        builder.HasIndex(x => new { x.OrganizationId, x.WorkflowId, x.StartedAtUtc });

        builder.HasOne(x => x.Workflow)
            .WithMany(w => w.Executions)
            .HasForeignKey(x => x.WorkflowId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Ticket)
            .WithMany()
            .HasForeignKey(x => x.TicketId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class WorkflowExecutionLogConfiguration : IEntityTypeConfiguration<WorkflowExecutionLog>
{
    public void Configure(EntityTypeBuilder<WorkflowExecutionLog> builder)
    {
        builder.ToTable("WorkflowExecutionLogs");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.StepName).IsRequired().HasMaxLength(150);
        builder.Property(x => x.NodeType).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Outcome).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Details).HasMaxLength(1000);

        builder.HasIndex(x => new { x.WorkflowExecutionId, x.ExecutedAtUtc });

        builder.HasOne(x => x.WorkflowExecution)
            .WithMany(e => e.Logs)
            .HasForeignKey(x => x.WorkflowExecutionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
