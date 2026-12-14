using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Orquestra.API.Middlewares;

namespace Orquestra.UnitTests.Tests.API;

public sealed class CsrfOriginMiddlewareTests
{
    [Theory]
    [InlineData("https://frontend.example", 204)]
    [InlineData("https://api.example", 204)]
    [InlineData("https://untrusted.example", 403)]
    [InlineData(null, 403)]
    public async Task InvokeAsync_ValidatesOriginForMutations(string? origin, int expectedStatusCode)
    {
        bool nextCalled = false;
        CsrfOriginMiddleware middleware = CreateMiddleware(context =>
        {
            nextCalled = true;
            context.Response.StatusCode = 204;
            return Task.CompletedTask;
        });
        DefaultHttpContext context = new();
        context.Request.Method = HttpMethods.Post;
        context.Request.Path = "/api/User";
        context.Request.Scheme = "https";
        context.Request.Host = new HostString("api.example");
        if (origin is not null)
        {
            context.Request.Headers.Origin = origin;
        }

        await middleware.InvokeAsync(context);

        Assert.Equal(expectedStatusCode, context.Response.StatusCode);
        Assert.Equal(expectedStatusCode == 204, nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_AllowsSignedWebhookPathWithoutBrowserOrigin()
    {
        bool nextCalled = false;
        CsrfOriginMiddleware middleware = CreateMiddleware(context =>
        {
            nextCalled = true;
            context.Response.StatusCode = 204;
            return Task.CompletedTask;
        });
        DefaultHttpContext context = new();
        context.Request.Method = HttpMethods.Post;
        context.Request.Path = "/api/CompanyInvoice/MercadoPago/Webhook";

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal(204, context.Response.StatusCode);
    }

    private static CsrfOriginMiddleware CreateMiddleware(RequestDelegate next)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Urls:Development:Frontend"] = "https://frontend.example",
                ["Urls:Production:Frontend"] = "https://production.example",
                ["Urls:Production:Frontend_2"] = "https://production-alt.example"
            })
            .Build();

        return new CsrfOriginMiddleware(next, configuration);
    }
}
