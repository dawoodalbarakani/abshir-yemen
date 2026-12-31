using AbshirYemen.Api.Modules.Applications;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class ApplicationLifecycleTests
{
    [Theory]
    [InlineData(ApplicationStatus.Draft, ApplicationStatus.Submitted)]
    [InlineData(ApplicationStatus.Submitted, ApplicationStatus.UnderReview)]
    [InlineData(ApplicationStatus.UnderReview, ApplicationStatus.AwaitingUser)]
    [InlineData(ApplicationStatus.AwaitingUser, ApplicationStatus.InProgress)]
    [InlineData(ApplicationStatus.InProgress, ApplicationStatus.Completed)]
    [InlineData(ApplicationStatus.UnderReview, ApplicationStatus.Rejected)]
    [InlineData(ApplicationStatus.Draft, ApplicationStatus.Cancelled)]
    public void Allows_defined_forward_transitions(ApplicationStatus current, ApplicationStatus next)
    {
        Assert.True(ApplicationLifecycle.CanTransition(current, next));
    }

    [Theory]
    [InlineData(ApplicationStatus.Completed, ApplicationStatus.InProgress)]
    [InlineData(ApplicationStatus.Rejected, ApplicationStatus.Submitted)]
    [InlineData(ApplicationStatus.Cancelled, ApplicationStatus.Submitted)]
    [InlineData(ApplicationStatus.Draft, ApplicationStatus.Completed)]
    [InlineData(ApplicationStatus.Submitted, ApplicationStatus.Completed)]
    public void Rejects_undefined_transitions(ApplicationStatus current, ApplicationStatus next)
    {
        Assert.False(ApplicationLifecycle.CanTransition(current, next));
    }
}
