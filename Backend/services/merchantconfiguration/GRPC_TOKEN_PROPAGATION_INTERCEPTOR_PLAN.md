# gRPC Token Propagation with Interceptors - Professional Architecture Plan

## 🎯 Overview

Implement JWT token propagation between microservices using gRPC interceptors following ABP Framework best practices and industry standards.

---

## 📊 Architecture Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                     CLIENT (REST API)                        │
│                   Auth Server / Mobile App                   │
│                                                               │
└─────────────────┬──────────────────────────────────────────┘
                  │ 1. POST /api/auth/softpos/login
                  │    Authorization: Bearer {JWT_TOKEN}
                  │
                  ▼
        ┌──────────────────────────────┐
        │   API GATEWAY / CONTROLLER    │
        │  (Extract JWT from Header)    │
        └────────────┬─────────────────┘
                     │
                     │ 2. gRPC Call
                     │    (JWT in metadata)
                     │
                     ▼
        ┌──────────────────────────────────┐
        │  CLIENT INTERCEPTOR              │
        │  (Inject Token to gRPC Metadata) │
        │  ├─ Authorization: Bearer {JWT}  │
        │  └─ Propagate-Headers: [...]     │
        └────────────┬─────────────────────┘
                     │
                     │ gRPC Stream + Metadata
                     │
                     ▼
        ┌──────────────────────────────────┐
        │  SERVER INTERCEPTOR              │
        │  (Extract Token from Metadata)   │
        │  ├─ Validate JWT Signature       │
        │  ├─ Check Token Expiry           │
        │  └─ Set HttpContext User         │
        └────────────┬─────────────────────┘
                     │
                     ▼
        ┌──────────────────────────────────┐
        │   GRPC SERVICE HANDLER           │
        │   (Access ICurrentUser)          │
        │   ├─ UserId                      │
        │   ├─ Claims (user_operators)     │
        │   └─ IsAuthenticated             │
        └──────────────────────────────────┘
```

---

## 🔑 Key Components

### 1. **Client Interceptor** (Calling Service)
**Location:** `Grpc/Interceptors/AuthTokenClientInterceptor.cs`

```csharp
public class AuthTokenClientInterceptor : Interceptor
{
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<AuthTokenClientInterceptor> _logger;

    public AuthTokenClientInterceptor(
        ICurrentUser currentUser,
        ILogger<AuthTokenClientInterceptor> logger)
    {
        _currentUser = currentUser;
        _logger = logger;
    }

    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(
        TRequest request,
        ClientInterceptorContext<TRequest, TResponse> context,
        AsyncClientCallContinuation<TRequest, TResponse> continuation)
    {
        AddAuthMetadata(context.Options);
        return continuation(request, context);
    }

    private void AddAuthMetadata(CallOptions options)
    {
        if (!_currentUser.IsAuthenticated)
        {
            _logger.LogDebug("User not authenticated, skipping token propagation");
            return;
        }

        var metadata = options.Headers ?? new Metadata();
        
        // Get token from HttpContext (set by JWT middleware)
        var token = GetTokenFromContext();
        if (!string.IsNullOrEmpty(token))
        {
            metadata.Add("Authorization", $"Bearer {token}");
            _logger.LogDebug("Token propagated to gRPC call");
        }

        // Propagate other headers (e.g., tenant, correlation ID)
        PropagateContextHeaders(metadata);

        options = options.WithHeaders(metadata);
    }

    private string GetTokenFromContext()
    {
        // Implementation: Extract from HttpContext.Session or ITokenProvider
    }

    private void PropagateContextHeaders(Metadata metadata)
    {
        // Propagate: X-Tenant-Id, X-Correlation-Id, etc.
    }
}
```

### 2. **Server Interceptor** (Receiving Service)
**Location:** `Grpc/Interceptors/AuthTokenServerInterceptor.cs`

```csharp
public class AuthTokenServerInterceptor : Interceptor
{
    private readonly ITokenValidator _tokenValidator;
    private readonly ILogger<AuthTokenServerInterceptor> _logger;

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            // Extract token from gRPC metadata
            var authHeader = context.RequestHeaders
                .FirstOrDefault(x => x.Key == "authorization")?.Value;

            if (!string.IsNullOrEmpty(authHeader))
            {
                var token = authHeader.Replace("Bearer ", "");
                
                // Validate token
                var principal = await _tokenValidator.ValidateAsync(token);
                
                if (principal != null)
                {
                    // Set principal in HttpContext so ICurrentUser can access it
                    context.GetHttpContext().User = principal;
                    _logger.LogDebug("Token validated, principal set in context");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error processing auth token in gRPC interceptor");
            throw new RpcException(
                new Status(StatusCode.Unauthenticated, "Invalid authentication token"));
        }

        return await continuation(request, context);
    }
}
```

### 3. **Client Registration**
**Location:** `CMIBillsAuthServerModule.cs` (Auth Server calling POSAuthentication)

```csharp
[DependsOn(typeof(AbpGrpcClientModule))]
public class CMIBillsAuthServerModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // Register gRPC client with interceptor
        context.Services.AddGrpcClient<POSAuthenticationPublic.POSAuthenticationPublicClient>(
            options => options.Address = new Uri(configuration["RemoteServices:POSAuthentication:GrpcUrl"]))
            .AddInterceptor(() => 
                new AuthTokenClientInterceptor(
                    // Resolve from DI
                ));
    }
}
```

### 4. **Server Registration**
**Location:** `CMIBillsMerchantConfigurationModule.cs`

```csharp
public class CMIBillsMerchantConfigurationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddScoped<AuthTokenServerInterceptor>();
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            // Register server interceptor
            endpoints.MapGrpcService<MerchantConfigGrpcService>()
                .AddInterceptor<AuthTokenServerInterceptor>();
        });
    }
}
```

---

## 🔐 Token Flow Details

### Flow 1: REST Endpoint → gRPC Call

```
1. Client sends REST request with JWT
   POST /api/auth/softpos/login
   Authorization: Bearer eyJhbGc...

2. Controller extracts token
   var token = HttpContext.GetTokenFromAuthHeader();

3. Controller calls gRPC service
   var response = await _grpcClient.GetTerminalTypeByIdAsync(request);

4. Client Interceptor intercepts
   - Extracts ICurrentUser (set by ABP JWT middleware)
   - Adds token to gRPC metadata
   - Sends: metadata["Authorization"] = "Bearer eyJhbGc..."

5. Server Interceptor intercepts incoming gRPC call
   - Reads metadata["Authorization"]
   - Validates JWT signature
   - Sets HttpContext.User
   - ICurrentUser now has access to claims

6. Service handler executes
   - var userId = _currentUser.Id;
   - var roles = _currentUser.Roles;
```

### Flow 2: Metadata Headers to Propagate

| Header | Purpose | Example |
|--------|---------|---------|
| `Authorization` | JWT Token | `Bearer eyJhbGc...` |
| `X-Tenant-Id` | Multi-tenant ID | `550e8400-e29b-41d4-a716-446655440000` |
| `X-Correlation-Id` | Request tracing | `req-12345-abcde` |
| `X-User-Id` | User context | `550e8400-e29b-41d4-a716-446655440001` |
| `X-User-Name` | Audit logging | `john.doe` |

---

## 🛠️ Implementation Checklist

### Phase 1: Core Infrastructure

- [ ] Create `Grpc/Interceptors/` folder in both services
- [ ] Implement `AuthTokenClientInterceptor.cs`
- [ ] Implement `AuthTokenServerInterceptor.cs`
- [ ] Create `Services/Tokens/ITokenValidator.cs`
- [ ] Create `Services/Tokens/TokenValidator.cs` (validate JWT signature + expiry)
- [ ] Register interceptors in module files

### Phase 2: Integration

- [ ] Update `CMIBillsAuthServerModule.cs` to register client interceptor
- [ ] Update `CMIBillsMerchantConfigurationModule.cs` to register server interceptor
- [ ] Update gRPC client instantiation to include interceptor

### Phase 3: Testing

- [ ] Unit test: Client interceptor adds token to metadata
- [ ] Unit test: Server interceptor validates token
- [ ] Integration test: REST call → gRPC call → Token verified
- [ ] Security test: Invalid token → RpcException(Unauthenticated)
- [ ] Security test: Expired token → RpcException(Unauthenticated)

### Phase 4: Monitoring & Observability

- [ ] Log all token validation (success/failure)
- [ ] Add correlation ID tracing
- [ ] Monitor interceptor performance
- [ ] Alert on authentication failures

---

## 📋 Security Considerations

### ✅ DO:

1. **Validate Token Signature** — Always verify JWT signature before accepting
2. **Check Token Expiry** — Reject expired tokens
3. **Use HTTPS** — Both REST and gRPC must use TLS
4. **Implement Circuit Breaker** — Fail gracefully if token service unavailable
5. **Log Security Events** — Track all auth failures
6. **Add Rate Limiting** — Prevent token validation attacks
7. **Use Short TTL** — JWT tokens should expire quickly (15-60 min)
8. **Refresh Token Rotation** — Implement refresh token mechanism

### ❌ DON'T:

1. Don't store tokens in logs
2. Don't accept tokens without signature validation
3. Don't skip expiry checks
4. Don't propagate tokens over unencrypted connections
5. Don't cache validated tokens without TTL
6. Don't hardcode secrets in code

---

## 🔄 Token Lifecycle

```
┌─────────────────┐
│  1. Generate    │
│  JWT Token      │
│  (Auth Server)  │
└────────┬────────┘
         │
         ▼
┌─────────────────┐
│  2. Return to   │
│  REST Client    │
│  (15 min TTL)   │
└────────┬────────┘
         │
         ▼
┌─────────────────┐
│  3. Client Sends│
│  in Header      │
│  Authorization: │
│  Bearer {token} │
└────────┬────────┘
         │
         ▼
┌──────────────────────┐
│  4. Client           │
│  Interceptor         │
│  Extracts Token      │
│  Adds to Metadata    │
└────────┬─────────────┘
         │
         ▼
┌──────────────────────┐
│  5. Server           │
│  Interceptor         │
│  Reads Metadata      │
│  Validates Signature │
│  Checks Expiry       │
└────────┬─────────────┘
         │
    ┌────┴────┐
    │          │
    ▼          ▼
┌───────┐  ┌──────────┐
│Valid  │  │ Invalid/ │
│Token  │  │ Expired  │
│✓      │  │ ✗        │
└───┬───┘  └────┬─────┘
    │           │
    ▼           ▼
┌───────┐  ┌──────────────┐
│Access │  │RpcException  │
│ Granted
│       │  │Unauthenticated
│       │  │              │
└───────┘  └──────────────┘
```

---

## 📊 Performance Impact

| Operation | Time | Notes |
|-----------|------|-------|
| Token extraction | 0.1ms | Simple header read |
| JWT validation | 2-5ms | Cryptographic verification |
| Claims extraction | 0.2ms | JSON parsing |
| Metadata serialization | 0.1ms | gRPC protobuf |
| **Total intercept overhead** | **2-5ms** | Per gRPC call |

**Optimization:** Cache validated tokens (5-10 sec) to reduce CPU cost

---

## 🚀 Deployment Checklist

- [ ] Enable TLS for all gRPC connections
- [ ] Configure token validator with production signing key
- [ ] Set appropriate token TTL (15-60 minutes)
- [ ] Enable request/response logging for audit trail
- [ ] Configure alerting on auth failures
- [ ] Load test with token validation enabled
- [ ] Test failover: what if token validator is down?
- [ ] Verify claims propagate to ICurrentUser

---

## 📚 References

- [gRPC Interceptors](https://grpc.io/docs/guides/performance-best-practices/)
- [ABP Framework gRPC](https://docs.abp.io/en/abp/latest/gRPC)
- [JWT Best Practices](https://tools.ietf.org/html/rfc8949)
- [OpenTelemetry gRPC](https://opentelemetry.io/docs/instrumentation/net/)

---

## 🔄 Next Steps

1. **Review this plan** with security team
2. **Implement Phase 1** (interceptor classes)
3. **Add token validator** (validate JWT signature)
4. **Test token propagation** (end-to-end)
5. **Monitor in production** (logging + observability)
6. **Iterate on TTL** based on usage patterns
