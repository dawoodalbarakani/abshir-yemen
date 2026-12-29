using AbshirYemen.Api.Modules.Services;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class ServiceCatalogPolicyTests
{
    [Theory]
    [InlineData(" Identity ", "identity")]
    [InlineData("civil-status", "civil-status")]
    [InlineData("service-2026", "service-2026")]
    public void Slug_normalization_trims_and_lowercases_valid_values(string input, string expected)
    {
        var valid = ServiceCatalogPolicy.TryNormalizeSlug(input, out var normalized);

        Assert.True(valid);
        Assert.Equal(expected, normalized);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("-leading")]
    [InlineData("trailing-")]
    [InlineData("two--hyphens")]
    [InlineData("has spaces")]
    [InlineData("contains_underscore")]
    [InlineData("عربي")]
    public void Slug_normalization_rejects_invalid_values(string input)
    {
        Assert.False(ServiceCatalogPolicy.TryNormalizeSlug(input, out _));
    }

    [Fact]
    public void Category_validation_accepts_arabic_name_and_nonnegative_sort_order()
    {
        Assert.Null(ServiceCatalogPolicy.ValidateCategory("خدمات الأحوال المدنية", 10));
    }

    [Theory]
    [InlineData("", 0)]
    [InlineData("   ", 0)]
    [InlineData("اسم طويل", -1)]
    public void Category_validation_rejects_missing_name_or_negative_sort_order(string name, int sortOrder)
    {
        Assert.NotNull(ServiceCatalogPolicy.ValidateCategory(name, sortOrder));
    }

    [Fact]
    public void Requirement_validation_accepts_supported_mime_types_and_safe_file_size()
    {
        Assert.Null(ServiceCatalogPolicy.ValidateRequirement(
            "صورة الهوية",
            "صورة واضحة من الوجهين",
            "application/pdf,image/jpeg,image/png",
            5 * 1024 * 1024,
            1));
    }

    [Theory]
    [InlineData("", "application/pdf", 1024, 0)]
    [InlineData("مستند", "", 1024, 0)]
    [InlineData("مستند", "application/pdf", 0, 0)]
    [InlineData("مستند", "application/pdf", 52428801, 0)]
    [InlineData("مستند", "not-a-mime-type", 1024, 0)]
    [InlineData("مستند", "application/pdf,,image/png", 1024, 0)]
    [InlineData("مستند", "application/pdf", 1024, -1)]
    public void Requirement_validation_rejects_invalid_metadata(
        string name,
        string mimeTypes,
        long maxFileSizeBytes,
        int sortOrder)
    {
        Assert.NotNull(ServiceCatalogPolicy.ValidateRequirement(
            name,
            null,
            mimeTypes,
            maxFileSizeBytes,
            sortOrder));
    }
}
