namespace AbshirYemen.Api.Modules.Applications;

public static class ApplicationAttachmentPolicy
{
    public static bool CanTransition(ApplicationAttachmentStatus current, ApplicationAttachmentStatus next) =>
        current switch
        {
            ApplicationAttachmentStatus.Uploaded =>
                next is ApplicationAttachmentStatus.UnderReview or ApplicationAttachmentStatus.Accepted or ApplicationAttachmentStatus.Rejected,
            ApplicationAttachmentStatus.UnderReview =>
                next is ApplicationAttachmentStatus.Accepted or ApplicationAttachmentStatus.Rejected,
            _ => false
        };

    public static string? ValidateReview(ApplicationAttachmentStatus status, string? note)
    {
        if (status is not (ApplicationAttachmentStatus.UnderReview or ApplicationAttachmentStatus.Accepted or ApplicationAttachmentStatus.Rejected))
            return "Unsupported document review status.";
        if (note?.Length > 1000)
            return "Review note must not exceed 1000 characters.";
        if (status == ApplicationAttachmentStatus.Rejected && string.IsNullOrWhiteSpace(note))
            return "A rejection reason is required.";
        return null;
    }
}
