using OpsFlow.Domain.Rules;

namespace OpsFlow.UnitTests.Tickets;

public sealed class TicketLifecycleTests
{
    [Theory]
    [InlineData("New", "Triaged", true)]
    [InlineData("New", "Resolved", false)]
    [InlineData("In Progress", "Resolved", true)]
    [InlineData("Resolved", "Closed", true)]
    [InlineData("Cancelled", "New", false)]
    public void CanTransition_EnforcesStateMachine(string current, string next, bool expected)
    {
        Assert.Equal(expected, TicketLifecycle.CanTransition(current, next));
    }

    [Theory]
    [InlineData("Enterprise", "Critical", "Critical")]
    [InlineData("High", "High", "High")]
    public void CalculatePriority_ComputesExpectedMatrix(string impact, string urgency, string expected)
    {
        Assert.Equal(expected, TicketLifecycle.CalculatePriority(impact, urgency));
    }
}
