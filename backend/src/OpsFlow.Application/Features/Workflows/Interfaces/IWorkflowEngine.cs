using OpsFlow.Domain.Entities;

namespace OpsFlow.Application.Features.Workflows.Interfaces;

public interface IWorkflowEngine
{
    Task<int> ExecuteForTicketAsync(Ticket ticket, string triggerType, CancellationToken cancellationToken = default);
    Task<WorkflowExecution> ExecuteWorkflowAsync(Workflow workflow, Ticket ticket, CancellationToken cancellationToken = default);
    Task<WorkflowExecution> ResumeAfterApprovalAsync(
        WorkflowExecution execution,
        Ticket ticket,
        int pausedStepOrder,
        bool approved,
        CancellationToken cancellationToken = default);
}
