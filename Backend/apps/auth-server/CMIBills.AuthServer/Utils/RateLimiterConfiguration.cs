using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;

namespace CMIBills.AuthServer.Utils;

public static class RateLimiterConfiguration
{
    private static readonly string[] DefaultExcludedPaths = new[]
    {
        "/health-status",
        "/metrics",
        "/.well-known"
    };

    public static IServiceCollection AddAuthServerRateLimiter(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rateLimitConfig = configuration.GetSection("RateLimit:AuthServer").Get<RateLimitOptions>() ?? new RateLimitOptions();
        
        if (!rateLimitConfig.Enabled)
        {
            return services;
        }

        services.AddRateLimiter(options =>
        {
            // 1. Token Endpoint Limit - Defined but disabled by default
            if (rateLimitConfig.TokenEndpointLimit?.Enabled == true)
            {
                options.AddPolicy("TokenEndpointLimit", httpContext =>
                {
                    if (IsExcludedPath(httpContext.Request.Path, rateLimitConfig.GlobalLimit?.ExcludedPaths))
                    {
                        return RateLimitPartition.GetNoLimiter(string.Empty);
                    }

                    if (!IsTokenEndpoint(httpContext.Request.Path))
                    {
                        return RateLimitPartition.GetNoLimiter(string.Empty);
                    }

                    var clientId = GetClientIdentifier(httpContext);
                    httpContext.Items["RateLimit_Policy"] = "TokenEndpointLimit";
                    httpContext.Items["RateLimit_Value"] = rateLimitConfig.TokenEndpointLimit.Limit.ToString();
                    
                    return RateLimitPartition.GetFixedWindowLimiter($"token:{clientId}", _ =>
                        new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = rateLimitConfig.TokenEndpointLimit.Limit,
                            Window = TimeSpan.FromMinutes(rateLimitConfig.TokenEndpointLimit.WindowMinutes),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });
            }

            // 2. General IP Limit - Defined but disabled by default
            if (rateLimitConfig.GeneralIpLimit?.Enabled == true)
            {
                options.AddPolicy("GeneralIpLimit", httpContext =>
                {
                    if (IsExcludedPath(httpContext.Request.Path, rateLimitConfig.GlobalLimit?.ExcludedPaths))
                    {
                        return RateLimitPartition.GetNoLimiter(string.Empty);
                    }

                    var ipAddress = GetClientIp(httpContext);
                    httpContext.Items["RateLimit_Policy"] = "GeneralIpLimit";
                    httpContext.Items["RateLimit_Value"] = rateLimitConfig.GeneralIpLimit.Limit.ToString();
                    
                    return RateLimitPartition.GetFixedWindowLimiter(ipAddress, _ =>
                        new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = rateLimitConfig.GeneralIpLimit.Limit,
                            Window = TimeSpan.FromMinutes(rateLimitConfig.GeneralIpLimit.WindowMinutes),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });
            }

            // 3. Login Attempt Limit - Defined but disabled by default
            if (rateLimitConfig.LoginLimit?.Enabled == true)
            {
                options.AddPolicy("LoginAttemptLimit", httpContext =>
                {
                    if (!IsLoginEndpoint(httpContext.Request.Path))
                    {
                        return RateLimitPartition.GetNoLimiter(string.Empty);
                    }

                    var ipAddress = GetClientIp(httpContext);
                    httpContext.Items["RateLimit_Policy"] = "LoginAttemptLimit";
                    httpContext.Items["RateLimit_Value"] = rateLimitConfig.LoginLimit.Limit.ToString();
                    
                    return RateLimitPartition.GetFixedWindowLimiter($"login:{ipAddress}", _ =>
                        new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = rateLimitConfig.LoginLimit.Limit,
                            Window = TimeSpan.FromMinutes(rateLimitConfig.LoginLimit.WindowMinutes),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                });
            }

            // 4. GLOBAL limiter — the only limiter that auto-applies to every request (the AddPolicy
            //    limiters above only fire on endpoints that opt in via [EnableRateLimiting], which the
            //    framework token/login endpoints do not). We CHAIN two partitioned limiters so a request
            //    must pass BOTH: (a) per-USERNAME brute-force protection on the /connect/token password
            //    grant (F-09 — keyed by username, NOT IP, so shared-NAT terminals aren't punished), and
            //    (b) the coarse global DoS safety net. A request that is neither is only subject to (b).
            var chain = new List<PartitionedRateLimiter<HttpContext>>();

            // (a) F-09: per-username password brute-force limit on the OAuth password grant.
            if (rateLimitConfig.LoginLimit?.Enabled == true)
            {
                chain.Add(PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                {
                    if (!IsTokenEndpoint(httpContext.Request.Path) || !IsPasswordGrant(httpContext))
                    {
                        return RateLimitPartition.GetNoLimiter(string.Empty);
                    }

                    var username = GetUsername(httpContext);
                    httpContext.Items["RateLimit_Policy"] = "LoginAttemptLimit";
                    httpContext.Items["RateLimit_Value"] = rateLimitConfig.LoginLimit.Limit.ToString();

                    return RateLimitPartition.GetFixedWindowLimiter($"pwlogin:{username}", _ =>
                        new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = rateLimitConfig.LoginLimit.Limit,
                            Window = TimeSpan.FromMinutes(rateLimitConfig.LoginLimit.WindowMinutes),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                }));
            }

            // (b) Global DoS safety net.
            if (rateLimitConfig.GlobalLimit?.Enabled == true)
            {
                chain.Add(PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
                {
                    if (IsExcludedPath(httpContext.Request.Path, rateLimitConfig.GlobalLimit.ExcludedPaths))
                    {
                        return RateLimitPartition.GetNoLimiter(string.Empty);
                    }

                    if (httpContext.Items["RateLimit_Policy"] == null)
                    {
                        httpContext.Items["RateLimit_Policy"] = "GlobalLimit";
                        httpContext.Items["RateLimit_Value"] = rateLimitConfig.GlobalLimit.Limit.ToString();
                    }

                    return RateLimitPartition.GetFixedWindowLimiter("global", _ =>
                        new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = rateLimitConfig.GlobalLimit.Limit,
                            Window = TimeSpan.FromMinutes(rateLimitConfig.GlobalLimit.WindowMinutes),
                            QueueLimit = 0,
                            AutoReplenishment = true
                        });
                }));
            }

            if (chain.Count > 0)
            {
                options.GlobalLimiter = PartitionedRateLimiter.CreateChained(chain.ToArray());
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
                var path = context.HttpContext.Request.Path;
                var isLogin = IsLoginEndpoint(path);

                context.HttpContext.Response.Headers["Retry-After"] = retryAfter.ToString();
                context.HttpContext.Response.Headers["X-RateLimit-Limit"] = limit;
                context.HttpContext.Response.Headers["X-RateLimit-Remaining"] = "0";
                context.HttpContext.Response.Headers["X-RateLimit-Reset"] = resetTime.ToString();
                context.HttpContext.Response.Headers["X-RateLimit-Policy"] = policy;

                logger?.LogWarning("Rate limit exceeded for {Path} from {IP}. Policy: {Policy}, Limit: {Limit}, RetryAfter: {RetryAfter}s",
                    path,
                    GetClientIp(context.HttpContext),
                    policy,
                    limit,
                    retryAfter);

                var message = isLogin 
                    ? "Trop de tentatives de connexion. Veuillez patienter avant de réessayer."
                    : "Trop de requêtes. Veuillez patienter.";

                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    error = "Rate limit exceeded",
                    message = message,
                    retryAfter = $"{retryAfter}s",
                    source = "AuthServer",
                    timestamp = DateTime.UtcNow,
                    path = path.ToString(),
                    policy = policy,
                    limit = limit
                }, cancellationToken: token);
            };
        });

        return services;
    }

    private static bool IsExcludedPath(PathString path, string[]? excludedPaths)
    {
        var pathsToCheck = excludedPaths ?? DefaultExcludedPaths;
        var pathString = path.ToString().ToLowerInvariant();
        
        return pathsToCheck.Any(excluded => 
            pathString.StartsWith(excluded.ToLowerInvariant(), StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsTokenEndpoint(PathString path)
    {
        var pathString = path.ToString().ToLowerInvariant();
        return pathString.Contains("/connect/token") || 
               pathString.Contains("/connect/authorize");
    }

    private static bool IsLoginEndpoint(PathString path)
    {
        var pathString = path.ToString().ToLowerInvariant();
        return pathString.Contains("/account/login") ||
               pathString.Contains("/api/account/login");
    }

    // True when this is an OAuth password-grant request (the credential brute-force vector).
    private static bool IsPasswordGrant(HttpContext httpContext)
    {
        try
        {
            if (!httpContext.Request.HasFormContentType)
            {
                return false;
            }
            var grant = httpContext.Request.Form["grant_type"].FirstOrDefault();
            return string.Equals(grant, "password", StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false; // never let the limiter throw on a malformed/unbuffered body
        }
    }

    // Per-account partition key (username, lower-cased) for the password-grant brute-force limiter,
    // falling back to the client IP when the username is absent.
    private static string GetUsername(HttpContext httpContext)
    {
        try
        {
            if (httpContext.Request.HasFormContentType)
            {
                var u = httpContext.Request.Form["username"].FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(u))
                {
                    return u.Trim().ToLowerInvariant();
                }
            }
        }
        catch
        {
            // fall through to IP
        }
        return GetClientIp(httpContext);
    }

    private static string GetClientIdentifier(HttpContext httpContext)
    {
        var clientId = httpContext.Request.Form["client_id"].FirstOrDefault() ??
                      httpContext.Request.Query["client_id"].FirstOrDefault();
        
        if (!string.IsNullOrEmpty(clientId))
        {
            return $"client:{clientId}";
        }

        return GetClientIp(httpContext);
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

    private static string GetLimitFromContext(HttpContext context)
    {
        return context.Items["RateLimit_Value"]?.ToString() ?? "5000";
    }

    private static string GetPolicyFromContext(HttpContext context)
    {
        return context.Items["RateLimit_Policy"]?.ToString() ?? "GlobalLimit";
    }

    public class RateLimitOptions
    {
        public bool Enabled { get; set; } = true;
        public RateLimitLayerOptions? TokenEndpointLimit { get; set; }
        public RateLimitLayerOptions? GeneralIpLimit { get; set; }
        public RateLimitLayerOptions? LoginLimit { get; set; }
        public GlobalLimitOptions? GlobalLimit { get; set; }
    }

    public class RateLimitLayerOptions
    {
        public bool Enabled { get; set; } = false;
        public int Limit { get; set; }
        public int WindowMinutes { get; set; } = 1;
    }

    public class GlobalLimitOptions : RateLimitLayerOptions
    {
        public string[]? ExcludedPaths { get; set; }
    }

    private class RateLimiterLogger { }
}
