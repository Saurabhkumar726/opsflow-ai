namespace OpsFlow.Domain.Rules;

public static class TicketLifecycle
{
    private static readonly Dictionary<string, string[]> AllowedTransitions = new(StringComparer.Ordinal)
    {
        ["New"] = ["Triaged", "Assigned", "In Progress", "Escalated", "Cancelled"],
        ["Triaged"] = ["Assigned", "In Progress", "Escalated", "Cancelled"],
        ["Assigned"] = ["In Progress", "Pending", "Resolved", "Escalated", "Cancelled"],
        ["In Progress"] = ["Pending", "Resolved", "Escalated", "Cancelled"],
        ["Pending"] = ["In Progress", "Resolved", "Escalated", "Cancelled"],
        ["Escalated"] = ["Assigned", "In Progress", "Pending", "Resolved", "Cancelled"],
        ["Resolved"] = ["Closed", "Reopened"],
        ["Reopened"] = ["Triaged", "Assigned", "In Progress", "Resolved", "Cancelled"],
        ["Closed"] = ["Reopened"],
        ["Cancelled"] = []
    };

    public static bool CanTransition(string currentStatus, string nextStatus)
    {
        if (string.Equals(currentStatus, nextStatus, StringComparison.Ordinal))
        {
            return false;
        }

        return AllowedTransitions.TryGetValue(currentStatus, out var allowed) &&
               allowed.Contains(nextStatus, StringComparer.Ordinal);
    }

    public static string CalculatePriority(string impact, string urgency)
    {
        return (impact, urgency) switch
        {
            ("Enterprise", "Critical") or ("Enterprise", "High") or ("High", "Critical") => "Critical",
            ("High", "High") or ("Medium", "Critical") or ("Enterprise", "Medium") => "High",
            ("Low", "Low") => "Low",
            _ => "Medium"
        };
    }
}
