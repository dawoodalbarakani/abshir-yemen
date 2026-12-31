namespace AbshirYemen.Api.Modules.Applications;

public enum ApplicationStatus
{
    Draft,
    Submitted,
    UnderReview,
    AwaitingUser,
    InProgress,
    Completed,
    Rejected,
    Cancelled
}

public static class ApplicationLifecycle
{
    private static readonly IReadOnlyDictionary<ApplicationStatus, ApplicationStatus[]> AllowedTransitions =
        new Dictionary<ApplicationStatus, ApplicationStatus[]>
        {
            [ApplicationStatus.Draft] = [ApplicationStatus.Submitted, ApplicationStatus.Cancelled],
            [ApplicationStatus.Submitted] = [ApplicationStatus.UnderReview, ApplicationStatus.Cancelled],
            [ApplicationStatus.UnderReview] = [ApplicationStatus.AwaitingUser, ApplicationStatus.InProgress, ApplicationStatus.Rejected, ApplicationStatus.Cancelled],
            [ApplicationStatus.AwaitingUser] = [ApplicationStatus.InProgress, ApplicationStatus.Cancelled],
            [ApplicationStatus.InProgress] = [ApplicationStatus.AwaitingUser, ApplicationStatus.Completed, ApplicationStatus.Rejected],
            [ApplicationStatus.Completed] = [],
            [ApplicationStatus.Rejected] = [],
            [ApplicationStatus.Cancelled] = []
        };

    public static bool CanTransition(ApplicationStatus current, ApplicationStatus next) =>
        AllowedTransitions.TryGetValue(current, out var allowed) && allowed.Contains(next);
}
