namespace OpsFlow.Application.Features.Organizations.DTOs;

public sealed record UpdateOrganizationRequest(
    string Name,
    string TimeZone,
    string Currency,
    string Language);

public sealed record CreateDepartmentRequest(
    string Name,
    string Code,
    string? Description);

public sealed record UpdateDepartmentRequest(
    string Name,
    string Code,
    string? Description);

public sealed record CreateTeamRequest(
    Guid? DepartmentId,
    string Name,
    string? Description);

public sealed record AddTeamMemberRequest(
    Guid UserId,
    bool IsLead);

public sealed record InviteUserRequest(
    string FullName,
    string Email,
    Guid RoleId,
    string TemporaryPassword);

public sealed record UpdateUserStatusRequest(bool IsActive);

public sealed record UpdateProfileRequest(string FullName);
