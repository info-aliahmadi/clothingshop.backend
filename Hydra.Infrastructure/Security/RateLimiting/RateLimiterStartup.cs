using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Hydra.Kernel;
using Hydra.Kernel.Constants;
using Hydra.Kernel.GeneralModels;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.Infrastructure.Security.RateLimiting
{
    public static class RateLimiterPolicies
    {
        public const string AiGiftFinderPolicy = "AiGiftFinderPolicy";
    }

    public static class RateLimiterStartup
    {
        public static IServiceCollection AddRateLimiterConfig(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var settings = configuration
                .GetSection(RateLimitingSettings.SectionName)
                .Get<RateLimitingSettings>() ?? new RateLimitingSettings();

            services.Configure<RateLimitingSettings>(configuration.GetSection(RateLimitingSettings.SectionName));

            if (!settings.IsEnabled)
            {
                // If disabled, register a pass-through rate limiter 
                services.AddRateLimiter(_ => { });
                return services;
            }

            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Configure friendly localized JSON response on rejection
                options.OnRejected = async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.HttpContext.Response.ContentType = "application/json";

                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        var seconds = Math.Max(1, (int)retryAfter.TotalSeconds);
                        context.HttpContext.Response.Headers.RetryAfter = seconds.ToString();
                    }

                    var result = new Result<object>
                    {
                        Status = ResultStatusEnum.TooManyRequests,
                        Message = "تعداد درخواست‌های شما بیش از حد مجاز است. لطفاً چند دقیقه دیگر مجدداً تلاش نمایید."
                    };

                    await context.HttpContext.Response.WriteAsJsonAsync(result, cancellationToken);
                };

                // Sliding Window partition for AI Gift Finder
                options.AddPolicy(RateLimiterPolicies.AiGiftFinderPolicy, httpContext =>
                {
                    var isAuth = httpContext.User?.Identity?.IsAuthenticated == true;
                    string partitionKey;
                    int permitLimit;

                    if (isAuth && httpContext.User != null)
                    {
                        var claim = httpContext.User.FindFirst(CustomClaimTypes.Identity)
                            ?? httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
                        var userId = claim?.Value;

                        if (!string.IsNullOrWhiteSpace(userId))
                        {
                            partitionKey = $"auth_user_{userId}";
                            permitLimit = settings.AiGiftFinder.AuthenticatedPermitLimit;
                        }
                        else
                        {
                            var clientIp = ResolveClientIp(httpContext);
                            partitionKey = $"anon_ip_{clientIp}";
                            permitLimit = settings.AiGiftFinder.PermitLimit;
                        }
                    }
                    else
                    {
                        var clientIp = ResolveClientIp(httpContext);
                        partitionKey = $"anon_ip_{clientIp}";
                        permitLimit = settings.AiGiftFinder.PermitLimit;
                    }

                    return RateLimitPartition.GetSlidingWindowLimiter(
                        partitionKey,
                        _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = permitLimit,
                            Window = TimeSpan.FromMinutes(Math.Max(1, settings.AiGiftFinder.WindowMinutes)),
                            SegmentsPerWindow = Math.Max(1, settings.AiGiftFinder.SegmentsPerWindow),
                            QueueLimit = Math.Max(0, settings.AiGiftFinder.QueueLimit),
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst
                        });
                });
            });

            return services;
        }

        /// <summary>
        /// Resolves the actual client IP address taking into account Cloudflare and reverse proxies.
        /// </summary>
        public static string ResolveClientIp(HttpContext httpContext)
        {
            // 1. Cloudflare header
            if (httpContext.Request.Headers.TryGetValue("CF-Connecting-IP", out var cfIp) &&
                !string.IsNullOrWhiteSpace(cfIp))
            {
                return cfIp.ToString().Trim();
            }

            // 2. Standard forwarded header
            if (httpContext.Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedFor) &&
                !string.IsNullOrWhiteSpace(forwardedFor))
            {
                var firstIp = forwardedFor.ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)[0];
                if (!string.IsNullOrWhiteSpace(firstIp))
                {
                    return firstIp;
                }
            }

            // 3. Direct connection IP
            var remoteIp = httpContext.Connection.RemoteIpAddress;
            if (remoteIp != null)
            {
                // Map IPv4-mapped IPv6 to regular IPv4 if applicable
                return remoteIp.IsIPv4MappedToIPv6
                    ? remoteIp.MapToIPv4().ToString()
                    : remoteIp.ToString();
            }

            return "unknown_client";
        }
    }
}
