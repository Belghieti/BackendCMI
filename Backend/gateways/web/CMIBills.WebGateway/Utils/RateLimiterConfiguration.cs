using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace CMIBills.WebGateway.Utils;

public static class RateLimiterConfiguration
{
    public static IServiceCollection AddGatewayRateLimiter(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rateLimitConfig = configuration.GetSection("RateLimit:Gateway").Get<RateLimitOptions>() ?? new RateLimitOptions();
        
        // If rate limiting is completely disabled, return early
        if (!rateLimitConfig.Enabled)
        {
            return services;
        }

        services.AddRateLimiter(options =>
        {
            // 1. IP Protection (DDoS per IP) - Defined but disabled by default
            // Can be enabled in future by setting IpProtection.Enabled = true
            if (rateLimitConfig.IpProtection?.Enabled == true)
            {
                options.AddPolicy("IpProtection", httpContext =>
                {
                    if (IsExcludedPath(httpContext.Request.Path, rateLimitConfig.GlobalSafety?.ExcludedPaths))
                    {
                        return RateLimitPartition.GetNoLimiter(string.Empty);
                    }

                    var ipAddress = GetClientIp(httpContext);
                    httpContext.Items["RateLimit_Policy"] = "IpProtection";
                    httpContext.Items["RateLimit_Value"] = rateLimitConfig.IpProtection.Limit.ToString();
                    
                    return RateLimitPartition.GetFixedWindowLimiter(ipAddress, _ =>
                        new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = rateLimitConfig.IpProtection.Limit,
                            Window = TimeSpan.FromMinutes(rateLimitConfig.IpProtection.WindowMinutes),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });
            }

            // 2. User Limit (Authenticated users) - Defined but disabled by default
            // Can be enabled in future by setting UserLimit.Enabled = true
            if (rateLimitConfig.UserLimit?.Enabled == true)
            {
                options.AddPolicy("UserLimit", httpContext =>
                {
                    if (IsExcludedPath(httpContext.Request.Path, rateLimitConfig.GlobalSafety?.ExcludedPaths))
                    {
                        return RateLimitPartition.GetNoLimiter(string.Empty);
                    }

                    if (httpContext.User?.Identity?.IsAuthenticated != true)
                    {
                        return RateLimitPartition.GetNoLimiter(string.Empty);
                    }

                    string userKey = GetUserKey(httpContext);
                    httpContext.Items["RateLimit_Policy"] = "UserLimit";
                    httpContext.Items["RateLimit_Value"] = rateLimitConfig.UserLimit.Limit.ToString();
                    
                    return RateLimitPartition.GetSlidingWindowLimiter(userKey, _ =>
                        new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit = rateLimitConfig.UserLimit.Limit,
                            Window = TimeSpan.FromMinutes(rateLimitConfig.UserLimit.WindowMinutes),
                            SegmentsPerWindow = 5,
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });
            }

            // 3. Global Safety Net (ACTIVE) - This is the working rate limiter
            // 5000 total requests per minute across all IPs (blocks DDoS)
            if (rateLimitConfig.GlobalSafety?.Enabled == true)
            {
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                {
                    // Skip excluded paths (health checks and metrics only)
                    if (IsExcludedPath(httpContext.Request.Path, rateLimitConfig.GlobalSafety.ExcludedPaths))
                    {
                        return RateLimitPartition.GetNoLimiter(string.Empty);
                    }

                    // Use a single global partition (not per-IP) for true DDoS protection
                    // This counts ALL requests across all IPs together
                    httpContext.Items["RateLimit_Policy"] = "GlobalSafety";
                    httpContext.Items["RateLimit_Value"] = rateLimitConfig.GlobalSafety.Limit.ToString();
                    
                    return RateLimitPartition.GetFixedWindowLimiter("global", _ =>
                        new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = rateLimitConfig.GlobalSafety.Limit,
                            Window = TimeSpan.FromMinutes(rateLimitConfig.GlobalSafety.WindowMinutes),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });
            }

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            
            options.OnRejected = async (context, token) =>
            {
                var logger = context.HttpContext.RequestServices.GetService<ILogger<RateLimiterLogger>>();
                
                context.HttpContext.Response.ContentType = "application/json";
                
                var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfterValue)
                    ? (int)retryAfterValue.TotalSeconds
                    : 60;

                var limit = GetLimitFromContext(context.HttpContext);
                var resetTime = DateTimeOffset.UtcNow.AddSeconds(retryAfter).ToUnixTimeSeconds();
                var policy = GetPolicyFromContext(context.HttpContext);

                context.HttpContext.Response.Headers["Retry-After"] = retryAfter.ToString();
                context.HttpContext.Response.Headers["X-RateLimit-Limit"] = limit;
                context.HttpContext.Response.Headers["X-RateLimit-Remaining"] = "0";
                context.HttpContext.Response.Headers["X-RateLimit-Reset"] = resetTime.ToString();
                context.HttpContext.Response.Headers["X-RateLimit-Policy"] = policy;

                logger?.LogWarning("Rate limit exceeded for {Path} from {IP}. Policy: {Policy}, Limit: {Limit}, RetryAfter: {RetryAfter}s",
                    context.HttpContext.Request.Path,
                    GetClientIp(context.HttpContext),
                    policy,
                    limit,
                    retryAfter);

                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    error = "Rate limit exceeded",
                    message = "Trop de requêtes. Veuillez patienter.",
                    retryAfter = $"{retryAfter}s",
                    source = "API Gateway",
                    timestamp = DateTime.UtcNow,
                    path = context.HttpContext.Request.Path,
                    policy = policy,
                    limit = limit
                }, cancellationToken: token);
            };
        });

        return services;
    }

    private static bool IsExcludedPath(PathString path, string[]? excludedPaths)
    {
        if (excludedPaths == null || excludedPaths.Length == 0)
        {
            return false;
        }

        var pathString = path.ToString().ToLowerInvariant();
        return excludedPaths.Any(excluded => 
            pathString.StartsWith(excluded.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase));
    }

    private static string GetClientIp(HttpContext httpContext)
    {
        var forwardedFor = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            return forwardedFor.Split(',')[0].Trim();
        }

        var realIp = httpContext.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp))
        {
            return realIp;
        }

        return httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private static string GetUserKey(HttpContext httpContext)
    {
        if (httpContext.User?.Identity?.IsAuthenticated == true)
        {
            var userId = httpContext.User.FindFirst("sub")?.Value
                ?? httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? GetClientIp(httpContext);
            
            return $"user:{userId}";
        }
        return $"ip:{GetClientIp(httpContext)}";
    }

    private static string GetLimitFromContext(HttpContext context)
    {
        return context.Items["RateLimit_Value"]?.ToString() ?? "5000";
    }

    private static string GetPolicyFromContext(HttpContext context)
    {
        return context.Items["RateLimit_Policy"]?.ToString() ?? "GlobalSafety";
    }

    public class RateLimitOptions
    {
        public bool Enabled { get; set; } = true;
        public RateLimitLayerOptions? IpProtection { get; set; }
        public RateLimitLayerOptions? UserLimit { get; set; }
        public GlobalSafetyOptions? GlobalSafety { get; set; }
    }

    public class RateLimitLayerOptions
    {
        public bool Enabled { get; set; } = false;
        public int Limit { get; set; }
        public int WindowMinutes { get; set; }
    }

    public class GlobalSafetyOptions : RateLimitLayerOptions
    {
        public string[]? ExcludedPaths { get; set; }
    }

    private class RateLimiterLogger { }
}
