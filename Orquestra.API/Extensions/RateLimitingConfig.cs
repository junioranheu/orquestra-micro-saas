using Orquestra.Domain.Consts;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace Orquestra.API.Extensions;

public static class RateLimitingConfig
{
    public static IServiceCollection AddUserRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(SystemConsts.Policies.RateLimiting, httpContext =>
            {
                string userId = httpContext.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? httpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "anon";
                string path = httpContext.GetEndpoint() is RouteEndpoint endpoint ? endpoint.RoutePattern.RawText?.ToLowerInvariant() ?? string.Empty  : httpContext.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;
                string key = $"{userId}:{path}";

                return RateLimitPartition.GetTokenBucketLimiter(key, _ =>
                    new TokenBucketRateLimiterOptions
                    {
                        TokenLimit = 5,
                        TokensPerPeriod = 5,
                        ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    });
            });

            // Status code padrão 429;
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        });

        return services;
    }
}