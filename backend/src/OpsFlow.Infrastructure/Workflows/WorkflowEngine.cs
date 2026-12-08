using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Features.Workflows.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Domain.Rules;
using OpsFlow.Infrastructure.Persistence;

namespace OpsFlow.Infrastructure.Workflows;

public sealed class WorkflowEngine : IWorkflowEngine
{
    private const int MaxStepsPerRun = 50;
    private readonly OpsFlowDbContext _db;
    private readonly IDateTimeProvider _clock;

    public WorkflowEngine(OpsFlowDbContext db, IDateTimeProvider clock)
    {
        _db = db;
        _clock = clock;
    }

    public async Task<int> ExecuteForTicketAsync(
        Ticket ticket,
        string triggerType,
        CancellationToken cancellationToken = default)
    {
        var workflows = await _db.Workflows.IgnoreQueryFilters()
            .Include(w => w.Steps).ThenInclude(s => s.Conditions)
            .Include(w => w.Steps).ThenInclude(s => s.Actions)
            .Where(w =>
                w.OrganizationId == ticket.OrganizationId &&
                w.TriggerType == triggerType &&
                w.IsPublished &&
                w.IsActive &&
                !w.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var wf in workflows)
        {
            await ExecuteWorkflowAsync(wf, ticket, cancellationToken);
        }

        return workflows.Count;
    }

    public async Task<WorkflowExecution> ExecuteWorkflowAsync(
        Workflow workflow,
        Ticket ticket,
        CancellationToken cancellationToken = default)
    {
        var now = _clock.UtcNow;
        var execution = new WorkflowExecution
        {
            OrganizationId = ticket.OrganizationId,
            WorkflowId = workflow.Id,
            TicketId = ticket.Id,
            TriggerType = workflow.TriggerType,
            Status = "Running",
            StartedAtUtc = now
        };
        _db.WorkflowExecutions.Add(execution);

        var firstOrder = workflow.Steps.Where(s => !s.IsDeleted).Select(s => (int?)s.StepOrder).Min();
        return await RunFromStepAsync(workflow, execution, ticket, firstOrder, cancellationToken);
    }

    public async Task<WorkflowExecution> ResumeAfterApprovalAsync(
        WorkflowExecution execution,
        Ticket ticket,
        int pausedStepOrder,
        bool approved,
        CancellationToken cancellationToken = default)
    {
        var workflow = await _db.Workflows.IgnoreQueryFilters()
            .Include(w => w.Steps).ThenInclude(s => s.Conditions)
            .Include(w => w.Steps).ThenInclude(s => s.Actions)
            .FirstOrDefaultAsync(w => w.Id == execution.WorkflowId && !w.IsDeleted, cancellationToken);

        if (workflow is null)
        {
            execution.Status = "Failed";
            execution.ErrorMessage = "Workflow definition not found.";
            execution.CompletedAtUtc = _clock.UtcNow;
            return execution;
        }

        var pausedStep = workflow.Steps.FirstOrDefault(s => !s.IsDeleted && s.StepOrder == pausedStepOrder);
        if (!approved)
        {
            if (pausedStep is not null)
            {
                LogStep(execution, pausedStep, "ApprovalRejected", "Workflow terminated due to approval rejection.");
            }
            execution.Status = "Rejected";
            execution.CompletedAtUtc = _clock.UtcNow;
            return execution;
        }

        if (pausedStep is not null)
        {
            LogStep(execution, pausedStep, "ApprovalGranted", "Approval granted; resuming workflow execution.");
        }

        execution.Status = "Running";
        return await RunFromStepAsync(workflow, execution, ticket, pausedStep?.NextStepOrder, cancellationToken);
    }

    private async Task<WorkflowExecution> RunFromStepAsync(
        Workflow workflow,
        WorkflowExecution execution,
        Ticket ticket,
        int? startStepOrder,
        CancellationToken cancellationToken)
    {
        var stepsByOrder = workflow.Steps
            .Where(s => !s.IsDeleted)
            .OrderBy(s => s.StepOrder)
            .ToDictionary(s => s.StepOrder);

        if (stepsByOrder.Count == 0 || !startStepOrder.HasValue)
        {
            execution.Status = "Completed";
            execution.CompletedAtUtc = _clock.UtcNow;
            return execution;
        }

        int? currentOrder = startStepOrder;
        var visited = 0;

        try
        {
            while (currentOrder.HasValue && visited < MaxStepsPerRun)
            {
                visited++;
                if (!stepsByOrder.TryGetValue(currentOrder.Value, out var step))
                {
                    break;
                }

                if (step.NodeType == "End")
                {
                    LogStep(execution, step, "Executed", "Workflow reached End node.");
                    break;
                }

                if (step.NodeType == "Condition")
                {
                    int? matchedTarget = null;
                    foreach (var cond in step.Conditions.Where(c => !c.IsDeleted))
                    {
                        if (EvaluateCondition(ticket, cond))
                        {
                            matchedTarget = cond.TargetStepOrder;
                            LogStep(execution, step, "ConditionMatched", $"{cond.Field} {cond.Operator} {cond.Value}");
                            break;
                        }
                    }

                    if (!matchedTarget.HasValue)
                    {
                        LogStep(execution, step, "ConditionSkipped", "No condition matched; following default next step.");
                    }

                    currentOrder = matchedTarget ?? step.NextStepOrder;
                    continue;
                }

                if (step.NodeType == "Approval")
                {
                    _db.ApprovalRequests.Add(new ApprovalRequest
                    {
                        OrganizationId = ticket.OrganizationId,
                        TicketId = ticket.Id,
                        WorkflowExecutionId = execution.Id,
                        WorkflowStepOrder = step.StepOrder,
                        Title = $"{workflow.Name}: {step.Name}",
                        Description = $"Approval required for ticket {ticket.TicketNumber} ({ticket.Title}).",
                        ApprovalType = "Single",
                        Status = "Pending",
                        RequiredApprovals = 1,
                        RequestedByUserId = ticket.RequesterId
                    });

                    LogStep(execution, step, "Waiting", "Workflow paused awaiting approval.");
                    execution.Status = "WaitingApproval";
                    return execution;
                }

                foreach (var action in step.Actions.Where(a => !a.IsDeleted))
                {
                    await ExecuteActionAsync(ticket, action, cancellationToken);
                }

                LogStep(execution, step, "Executed", $"Executed {step.Actions.Count} action(s).");
                currentOrder = step.NextStepOrder;
            }

            execution.Status = "Completed";
            execution.CompletedAtUtc = _clock.UtcNow;
        }
        catch (Exception ex)
        {
            execution.Status = "Failed";
            execution.ErrorMessage = ex.Message;
            execution.CompletedAtUtc = _clock.UtcNow;
        }

        return execution;
    }

    private void LogStep(WorkflowExecution execution, WorkflowStep step, string outcome, string details)
    {
        _db.WorkflowExecutionLogs.Add(new WorkflowExecutionLog
        {
            OrganizationId = execution.OrganizationId,
            WorkflowExecutionId = execution.Id,
            WorkflowStepId = step.Id,
            StepName = step.Name,
            NodeType = step.NodeType,
            Outcome = outcome,
            Details = details,
            ExecutedAtUtc = _clock.UtcNow
        });
    }

    private static bool EvaluateCondition(Ticket ticket, WorkflowCondition cond)
    {
        var actual = cond.Field switch
        {
            "Priority" => ticket.Priority,
            "Category" => ticket.Category,
            "Type" => ticket.Type,
            "Status" => ticket.Status,
            _ => string.Empty
        };

        return cond.Operator switch
        {
            "Equals" => string.Equals(actual, cond.Value, StringComparison.OrdinalIgnoreCase),
            "NotEquals" => !string.Equals(actual, cond.Value, StringComparison.OrdinalIgnoreCase),
            "Contains" => actual.Contains(cond.Value, StringComparison.OrdinalIgnoreCase),
            "In" => cond.Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Contains(actual, StringComparer.OrdinalIgnoreCase),
            _ => false
        };
    }

    private async Task ExecuteActionAsync(Ticket ticket, WorkflowAction action, CancellationToken ct)
    {
        using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(action.ParametersJson) ? "{}" : action.ParametersJson);
        var root = doc.RootElement;

        switch (action.ActionType)
        {
            case "SetStatus" when root.TryGetProperty("status", out var statusEl):
            {
                var next = statusEl.GetString();
                if (!string.IsNullOrWhiteSpace(next) && TicketLifecycle.CanTransition(ticket.Status, next))
                {
                    var old = ticket.Status;
                    ticket.Status = next;
                    _db.TicketHistories.Add(new TicketHistory
                    {
                        OrganizationId = ticket.OrganizationId,
                        TicketId = ticket.Id,
                        EventType = "StatusChanged",
                        OldValue = old,
                        NewValue = next,
                        Notes = "Updated by Workflow Engine"
                    });
                }
                break;
            }
            case "SetPriority" when root.TryGetProperty("priority", out var prioEl):
            {
                var prio = prioEl.GetString();
                if (!string.IsNullOrWhiteSpace(prio))
                {
                    ticket.Priority = prio;
                }
                break;
            }
            case "AssignTeam" when root.TryGetProperty("teamName", out var teamEl):
            {
                var teamName = teamEl.GetString();
                if (!string.IsNullOrWhiteSpace(teamName))
                {
                    var team = await _db.Teams.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(t => t.OrganizationId == ticket.OrganizationId && t.Name == teamName && !t.IsDeleted, ct);
                    if (team is not null)
                    {
                        ticket.TeamId = team.Id;
                    }
                }
                break;
            }
            case "AddNote" when root.TryGetProperty("body", out var bodyEl):
            {
                var body = bodyEl.GetString();
                if (!string.IsNullOrWhiteSpace(body))
                {
                    _db.TicketComments.Add(new TicketComment
                    {
                        OrganizationId = ticket.OrganizationId,
                        TicketId = ticket.Id,
                        AuthorUserId = ticket.RequesterId,
                        Body = $"[Workflow] {body}",
                        IsInternal = true
                    });
                }
                break;
            }
        }
    }
}
