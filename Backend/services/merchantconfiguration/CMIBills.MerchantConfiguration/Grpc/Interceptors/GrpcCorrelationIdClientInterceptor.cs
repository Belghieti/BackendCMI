using Grpc.Core;
using Grpc.Core.Interceptors;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Tracing;
using static Grpc.Core.Interceptors.Interceptor;

namespace CMIBills.MerchantConfiguration.Grpc.Interceptors
{
    /// <summary>
    /// Client interceptor to inject correlation ID from ABP's correlation context
    /// into outgoing gRPC request metadata for distributed tracing
    /// </summary>
    public class GrpcCorrelationIdClientInterceptor : Interceptor, ISingletonDependency
    {
        private const string CorrelationIdHeaderKey = "x-correlation-id";

        private readonly ICorrelationIdProvider _correlationIdProvider;
        private readonly ILogger<GrpcCorrelationIdClientInterceptor> _logger;

        public GrpcCorrelationIdClientInterceptor(
            ICorrelationIdProvider correlationIdProvider,
            ILogger<GrpcCorrelationIdClientInterceptor> logger)
        {
            _correlationIdProvider = correlationIdProvider;
            _logger = logger;
        }

        public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(
            TRequest request,
            ClientInterceptorContext<TRequest, TResponse> context,
            AsyncUnaryCallContinuation<TRequest, TResponse> continuation)
        {
            var newContext = AddCorrelationIdToMetadata(context);
            return continuation(request, newContext);
        }

        public override AsyncClientStreamingCall<TRequest, TResponse> AsyncClientStreamingCall<TRequest, TResponse>(
            ClientInterceptorContext<TRequest, TResponse> context,
            AsyncClientStreamingCallContinuation<TRequest, TResponse> continuation)
        {
            var newContext = AddCorrelationIdToMetadata(context);
            return continuation(newContext);
        }

        public override AsyncServerStreamingCall<TResponse> AsyncServerStreamingCall<TRequest, TResponse>(
            TRequest request,
            ClientInterceptorContext<TRequest, TResponse> context,
            AsyncServerStreamingCallContinuation<TRequest, TResponse> continuation)
        {
            var newContext = AddCorrelationIdToMetadata(context);
            return continuation(request, newContext);
        }

        public override AsyncDuplexStreamingCall<TRequest, TResponse> AsyncDuplexStreamingCall<TRequest, TResponse>(
            ClientInterceptorContext<TRequest, TResponse> context,
            AsyncDuplexStreamingCallContinuation<TRequest, TResponse> continuation)
        {
            var newContext = AddCorrelationIdToMetadata(context);
            return continuation(newContext);
        }

        private ClientInterceptorContext<TRequest, TResponse> AddCorrelationIdToMetadata<TRequest, TResponse>(
            ClientInterceptorContext<TRequest, TResponse> context)
            where TRequest : class
            where TResponse : class
        {
            var correlationId = _correlationIdProvider.Get();

            if (string.IsNullOrWhiteSpace(correlationId))
            {
                _logger.LogWarning("Correlation ID is null or empty, gRPC call will proceed without it");
                return context;
            }

            var headers = context.Options.Headers ?? new Metadata();

            // Remove existing correlation ID header if present
            var existingHeader = headers.FirstOrDefault(h =>
                h.Key.Equals(CorrelationIdHeaderKey, StringComparison.OrdinalIgnoreCase));

            if (existingHeader != null)
            {
                headers.Remove(existingHeader);
            }

            headers.Add(CorrelationIdHeaderKey, correlationId);

            _logger.LogDebug("Added correlation ID to gRPC metadata: {CorrelationId}", correlationId);

            var newOptions = context.Options.WithHeaders(headers);
            return new ClientInterceptorContext<TRequest, TResponse>(
                context.Method,
                context.Host,
                newOptions);
        }
    }
}
