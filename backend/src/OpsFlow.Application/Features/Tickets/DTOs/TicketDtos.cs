namespace OpsFlow.Application.Features.Tickets.DTOs;

public sealed record CreateTicketRequest(
    string Title,
    string Description,
    string Type,
    string Category,
    string? Subcategory,
    string? Priority,
    Guid? DepartmentId,
    Guid? TeamId,
    Guid? ServiceItemId,
    string? FormDataJson,
    string? Impact = null,
    string? Urgency = null,
    string? AffectedService = null);

public sealed record AssignTicketRequest(
    Guid? AssignedAgentId,
    Guid? TeamId);

public sealed record UpdateTicketStatusRequest(
    string Status,
    string? ResolutionSummary = null);
