using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Moq;
using Orquestra.API.Controllers;
using Orquestra.Application.UseCases.CompanyInvoices.ConfirmPayment;
using Orquestra.Application.UseCases.CompanyInvoices.Get;
using Orquestra.Application.UseCases.CompanyInvoices.Pay;
using Orquestra.Infrastructure.Services.MercadoPago;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Orquestra.IntegrationTests.Tests.CompanyInvoices;

public sealed class CompanyInvoiceWebhookTests
{
    [Fact]
    public async Task MercadoPagoWebhook_ShouldRejectMissingSignature()
    {
        Mock<IConfirmMercadoPagoPayment> confirm = new();
        CompanyInvoiceController controller = CreateController(confirm.Object);
        DefaultHttpContext httpContext = CreateHttpContext();
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

        JsonElement payload = JsonSerializer.SerializeToElement(new
        {
            type = "payment",
            data = new { id = Guid.NewGuid().ToString() }
        });

        IActionResult result = await controller.MercadoPagoWebhook(payload, CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result);
        confirm.Verify(x => x.Execute(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MercadoPagoWebhook_ShouldConfirmWhenSignatureIsValid()
    {
        const string secret = "integration-test-webhook-secret";
        string previousSecret = Environment.GetEnvironmentVariable("MERCADO_PAGO_WEBHOOK_SECRET") ?? string.Empty;
        Environment.SetEnvironmentVariable("MERCADO_PAGO_WEBHOOK_SECRET", secret);

        try
        {
            string resourceId = Guid.NewGuid().ToString();
            string requestId = Guid.NewGuid().ToString();
            string timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();

            Mock<IConfirmMercadoPagoPayment> confirm = new();
            CompanyInvoiceController controller = CreateController(confirm.Object);
            DefaultHttpContext httpContext = CreateHttpContext();
            httpContext.Request.Headers["X-Request-Id"] = requestId;
            httpContext.Request.Headers["X-Signature"] = $"ts={timestamp},v1={CreateSignature(secret, resourceId, requestId, timestamp)}";
            controller.ControllerContext = new ControllerContext { HttpContext = httpContext };

            JsonElement payload = JsonSerializer.SerializeToElement(new
            {
                type = "payment",
                data = new { id = resourceId }
            });

            IActionResult result = await controller.MercadoPagoWebhook(payload, CancellationToken.None);

            Assert.IsType<OkResult>(result);
            confirm.Verify(x => x.Execute(resourceId, "payment", It.IsAny<CancellationToken>()), Times.Once);
        }
        finally
        {
            Environment.SetEnvironmentVariable("MERCADO_PAGO_WEBHOOK_SECRET", string.IsNullOrEmpty(previousSecret) ? null : previousSecret);
        }
    }

    private static CompanyInvoiceController CreateController(IConfirmMercadoPagoPayment confirm)
    {
        IOptions<MercadoPagoSettings> options = Options.Create(new MercadoPagoSettings
        {
            WebhookSecret = "unused-when-environment-secret-is-set"
        });

        return new CompanyInvoiceController(
            Mock.Of<IGetCompanyInvoice>(),
            Mock.Of<IPayCompanyInvoice>(),
            confirm,
            options
        );
    }

    private static DefaultHttpContext CreateHttpContext()
    {
        return new DefaultHttpContext();
    }

    private static string CreateSignature(string secret, string resourceId, string requestId, string timestamp)
    {
        string manifest = $"id:{resourceId};request-id:{requestId};ts:{timestamp};";
        byte[] key = Encoding.UTF8.GetBytes(secret);
        byte[] data = Encoding.UTF8.GetBytes(manifest);

        using HMACSHA256 hmac = new(key);
        return Convert.ToHexString(hmac.ComputeHash(data)).ToLowerInvariant();
    }
}