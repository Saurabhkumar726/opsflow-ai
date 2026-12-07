using OpsFlow.Domain.Common;

namespace OpsFlow.Domain.Entities;

public sealed class SLAPolicy : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Priority { get; set; } = "Medium"; // Low | Medium | High | Critical
    public int ResponseTargetMinutes { get; set; } = 60;
    public int ResolutionTargetMinutes { get; set; } = 480;
    public bool BusinessHoursOnly { get; set; }
    public int BusinessStartHour { get; set; } = 9;
    public int BusinessEndHour { get; set; } = 17;
    public bool IsActive { get; set; } = true;

    public ICollection<EscalationRule> EscalationRules { get; set; } = new List<EscalationRule>();
}
