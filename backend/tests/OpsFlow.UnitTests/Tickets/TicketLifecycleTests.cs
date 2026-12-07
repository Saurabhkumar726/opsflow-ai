using OpsFlow.Domain.Rules;

namespace OpsFlow.UnitTests.Tickets;

public sealed class TicketLifecycleTests
{
    [Theory]
    [InlineData("New", "Assigned", true)]
    [InlineData("Assigned", "In Progress", true)]
    [InlineData("In Progress", "Resolved", true)]
    [InlineData("Resolved", "Closed", true)]
    [InlineData("Closed", "Reopened", true)]
    [InlineData("New", "Closed", false)]
    [InlineData("Cancelled", "In Progress", false)]
    [InlineData("New", "New", false)]
    public void CanTransition_EnforcesLifecycleRules(string current, string next, bool expected)
    {
        Assert.Equal(expected, TicketLifecycle.CanTransition(current, next));
    }

    [Theory]
    [InlineData("Enterprise", "Critical", "Critical")]
    [InlineData("High", "High", "High")]
    [InlineData("Low", "Low", "Low")]
    [InlineData("Medium", "Medium", "Medium")]
    public void CalculatePriority_MapsImpactAndUrgency(string impact, string urgency, string expected)
    {
        Assert.Equal(expected, TicketLifecycle.CalculatePriority(impact, urgency));
    }
}
