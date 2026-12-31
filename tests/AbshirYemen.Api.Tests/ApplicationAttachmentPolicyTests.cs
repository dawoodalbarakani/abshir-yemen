using AbshirYemen.Api.Modules.Applications;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class ApplicationAttachmentPolicyTests
{
    [Theory]
    [InlineData(ApplicationAttachmentStatus.Uploaded, ApplicationAttachmentStatus.UnderReview, true)]
    [InlineData(ApplicationAttachmentStatus.Uploaded, ApplicationAttachmentStatus.Accepted, true)]
    [InlineData(ApplicationAttachmentStatus.UnderReview, ApplicationAttachmentStatus.Rejected, true)]
    [InlineData(ApplicationAttachmentStatus.Accepted, ApplicationAttachmentStatus.UnderReview, false)]
    [InlineData(ApplicationAttachmentStatus.Rejected, ApplicationAttachmentStatus.Accepted, false)]
    public void Document_review_transitions_are_one_way(
        ApplicationAttachmentStatus current, ApplicationAttachmentStatus next, bool expected) =>
        Assert.Equal(expected, ApplicationAttachmentPolicy.CanTransition(current, next));

    [Fact]
    public void Rejection_requires_a_reason() =>
        Assert.NotNull(ApplicationAttachmentPolicy.ValidateReview(ApplicationAttachmentStatus.Rejected, " "));

    [Fact]
    public void Accepted_document_does_not_require_a_note() =>
        Assert.Null(ApplicationAttachmentPolicy.ValidateReview(ApplicationAttachmentStatus.Accepted, null));

    [Fact]
    public void Review_note_has_a_bounded_length() =>
        Assert.NotNull(ApplicationAttachmentPolicy.ValidateReview(ApplicationAttachmentStatus.UnderReview, new string('x', 1001)));
}
