using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using Orquestra.Infrastructure.Services.MercadoPago;

namespace Orquestra.IntegrationTests.Tests.CompanyInvoices;

public sealed class MercadoPagoServiceTests
{
    [Fact]
    public async Task CreatePreapproval_ShouldUseSandboxCheckoutUrlWithTestToken()
    {
        StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Created)
        {
            Content = new StringContent(
                "{\"id\":\"preapproval-123\",\"status\":\"pending\",\"external_reference\":\"invoice-123\",\"init_point\":\"https://www.mercadopago.com/checkout/prod\",\"sandbox_init_point\":\"https://sandbox.mercadopago.com/checkout/test\"}",
                Encoding.UTF8,
                "application/json")
        });

        HttpClient httpClient = new(handler);

        MercadoPagoService sut = new(httpClient, Options.Create(new MercadoPagoSettings
        {
            AccessToken = "TEST-sandbox-token"
        }));

        MercadoPagoPreapprovalOutput? result = await sut.CreatePreapproval(CreateInput());

        Assert.NotNull(result);
        Assert.Equal("preapproval-123", result.Id);
        Assert.Equal("pending", result.Status);
        Assert.Equal("https://sandbox.mercadopago.com/checkout/test", result.CheckoutUrl);
        Assert.True(handler.WasCalled);
        Assert.Equal(HttpMethod.Post, handler.Method);
        Assert.Equal("https://api.mercadopago.com/preapproval", handler.RequestUri?.ToString());
        Assert.Equal("Bearer", handler.Authorization?.Scheme);
        Assert.Equal("TEST-sandbox-token", handler.Authorization?.Parameter);
    }

    [Fact]
    public async Task CreatePreapproval_ShouldUseProductionCheckoutUrlWithProductionToken()
    {
        StubHttpMessageHandler handler = new(_ => new HttpResponseMessage(HttpStatusCode.Created)
        {
            Content = new StringContent(
                "{\"id\":\"preapproval-123\",\"status\":\"pending\",\"external_reference\":\"invoice-123\",\"init_point\":\"https://www.mercadopago.com/checkout/prod\",\"sandbox_init_point\":\"https://sandbox.mercadopago.com/checkout/test\"}",
                Encoding.UTF8,
                "application/json")
        });
        MercadoPagoService sut = new(new HttpClient(handler), Options.Create(new MercadoPagoSettings
        {
            AccessToken = "APP_USR-production-token"
        }));

        MercadoPagoPreapprovalOutput? result = await sut.CreatePreapproval(CreateInput());

        Assert.NotNull(result);
        Assert.Equal("https://www.mercadopago.com/checkout/prod", result.CheckoutUrl);
    }

    private static MercadoPagoPreapprovalInput CreateInput() => new()
    {
        Reason = "Plano teste",
        TransactionAmount = 10m,
        PayerEmail = "test@example.com",
        ExternalReference = "invoice-123",
        BackUrl = "https://example.com/return"
    };

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public bool WasCalled { get; private set; }
        public HttpMethod? Method { get; private set; }
        public Uri? RequestUri { get; private set; }
        public AuthenticationHeaderValue? Authorization { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            WasCalled = true;
            Method = request.Method;
            RequestUri = request.RequestUri;
            Authorization = request.Headers.Authorization;
            return Task.FromResult(responseFactory(request));
        }
    }
}