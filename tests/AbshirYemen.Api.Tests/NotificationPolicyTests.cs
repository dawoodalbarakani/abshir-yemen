using AbshirYemen.Api.Modules.Operations;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class NotificationPolicyTests
{
    [Fact]
    public void Notification_requires_bounded_title_and_body()
    {
        Assert.Null(NotificationPolicy.Validate("تحديث الطلب", "تم تحديث حالة طلبك."));
        Assert.NotNull(NotificationPolicy.Validate(" ", "Body"));
        Assert.NotNull(NotificationPolicy.Validate(new string('x', 161), "Body"));
        Assert.NotNull(NotificationPolicy.Validate("Title", " "));
        Assert.NotNull(NotificationPolicy.Validate("Title", new string('x', 4001)));
    }
}
