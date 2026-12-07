namespace OpsFlow.Application.Features.ServiceCatalog.DTOs;

public sealed record FormFieldDto(
    string Key,
    string Label,
    string Type,
    bool Required,
    IReadOnlyList<string>? Options = null,
    string? Placeholder = null);

public sealed record CreateServiceCatalogRequest(
    string Name,
    string Code,
    string Category,
    string? Description,
    int DisplayOrder);

public sealed record CreateServiceItemRequest(
    Guid ServiceCatalogId,
    Guid? OwnerTeamId,
    string Name,
    string Code,
    string? Description,
    string DefaultPriority,
    int EstimatedFulfillmentHours,
    bool RequiresApproval,
    IReadOnlyList<FormFieldDto>? FormFields);

public sealed record UpdateDynamicFormRequest(
    IReadOnlyList<FormFieldDto> FormFields);
