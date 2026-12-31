using AbshirYemen.Api.Modules.Applications;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class ApplicationAttachmentUploadPolicyTests
{
    [Theory]
    [InlineData("identity.pdf", "application/pdf", 100, true)]
    [InlineData("photo.png", "image/png", 100, true)]
    [InlineData("photo.jpg", "image/jpeg", 100, true)]
    [InlineData("script.exe", "application/octet-stream", 100, false)]
    [InlineData("fake.pdf", "image/png", 100, false)]
    [InlineData("empty.pdf", "application/pdf", 0, false)]
    [InlineData("large.pdf", "application/pdf", 10485761, false)]
    public void Upload_metadata_is_allowlisted(string name, string type, long size, bool expected) =>
        Assert.Equal(expected, ApplicationAttachmentUploadPolicy.ValidateMetadata(name, type, size) is null);

    [Fact]
    public void Pdf_signature_is_checked() =>
        Assert.True(ApplicationAttachmentUploadPolicy.HasValidSignature("application/pdf", "%PDF-1.7"u8));

    [Fact]
    public void Png_signature_is_checked() =>
        Assert.True(ApplicationAttachmentUploadPolicy.HasValidSignature("image/png", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));

    [Fact]
    public void Spoofed_signature_is_rejected() =>
        Assert.False(ApplicationAttachmentUploadPolicy.HasValidSignature("application/pdf", "not-a-pdf"u8));
}
