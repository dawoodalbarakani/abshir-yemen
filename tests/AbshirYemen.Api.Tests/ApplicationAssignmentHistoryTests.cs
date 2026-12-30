using AbshirYemen.Api.Modules.Applications;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class ApplicationAssignmentHistoryTests
{
    [Fact]
    public void Initial_assignment_is_recorded_without_a_previous_assignee()
    {
        var applicationId = Guid.NewGuid();
        var organizationId = Guid.NewGuid();
        var assigneeId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var assignedAt = DateTimeOffset.UtcNow;

        var history = ApplicationAssignmentHistory.Create(
            applicationId, organizationId, null, assigneeId, actorId, "Initial review", assignedAt);

        Assert.Equal("Assigned", history.Action);
        Assert.Null(history.PreviousAssignedToUserId);
        Assert.Equal(assigneeId, history.AssignedToUserId);
        Assert.Equal("Initial review", history.Note);
        Assert.Equal(assignedAt, history.AssignedAt);
    }

    [Fact]
    public void Reassignment_preserves_previous_and_new_assignees()
    {
        var previousAssignee = Guid.NewGuid();
        var nextAssignee = Guid.NewGuid();

        var history = ApplicationAssignmentHistory.Create(
            Guid.NewGuid(), Guid.NewGuid(), previousAssignee, nextAssignee,
            Guid.NewGuid(), "Workload balancing", DateTimeOffset.UtcNow);

        Assert.Equal("Reassigned", history.Action);
        Assert.Equal(previousAssignee, history.PreviousAssignedToUserId);
        Assert.Equal(nextAssignee, history.AssignedToUserId);
    }

    [Fact]
    public void Assignment_history_rejects_oversized_notes()
    {
        Assert.Throws<ArgumentException>(() => ApplicationAssignmentHistory.Create(
            Guid.NewGuid(), Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid(),
            new string('x', 1001), DateTimeOffset.UtcNow));
    }
}
