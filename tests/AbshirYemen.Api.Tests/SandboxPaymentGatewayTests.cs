using AbshirYemen.Api.Modules.Operations;
using Xunit;

namespace AbshirYemen.Api.Tests;

public sealed class SandboxPaymentGatewayTests
{
    [Fact]
    public async Task InitiateAsync_ReturnsSandboxReferenceWithoutExternalPayment()
    {
        var gateway = new SandboxPaymentGateway();
        var paymentId = Guid.NewGuid();

        var result = await gateway.InitiateAsync(paymentId, 250m, "YER", CancellationToken.None);

        Assert.Equal("Initiated", result.Status);
        Assert.Equal($"sandbox-{paymentId:N}", result.ProviderReference);
    }
}
