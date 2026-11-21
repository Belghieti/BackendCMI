using Grpc.Core;
using Grpc.Core.Interceptors;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Tracing;

namespace CMIBills.MerchantConfiguration.Grpc.Interceptors
{

    /// <summary>
    /// Server interceptor to extract correlation ID from incoming gRPC request metadata
    /// and set it in ABP's correlation context for distributed tracing
    /// </summary>
    public class GrpcCorrelationIdServerInterceptor : Interceptor, ISingletonDependency
    {
        private const string CorrelationIdHeaderKey = "x-correlation-id";

        private readonly ICorrelationIdProvider _correlationIdProvider;
        private readonly ILogger<GrpcCorrelationIdServerInterceptor> _logger;

        public GrpcCorrelationIdServerInterceptor(
            ICorrelationIdProvider correlationIdProvider,
            ILogger<GrpcCorrelationIdServerInterceptor> logger)
        {
            _correlationIdProvider = correlationIdProvider;
            _logger = logger;
        }

        public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
            TRequest request,
            ServerCallContext context,
            UnaryServerMethod<TRequest, TResponse> continuation)
        {
            ExtractAndSetCorrelationId(context);
            return await continuation(request, context);
        }

        public override async Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
            IAsyncStreamReader<TRequest> requestStream,
            ServerCallContext context,
            ClientStreamingServerMethod<TRequest, TResponse> continuation)
        {
            ExtractAndSetCorrelationId(context);
            return await continuation(requestStream, context);
        }

        public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
            TRequest request,
            IServerStreamWriter<TResponse> responseStream,
            ServerCallContext context,
            ServerStreamingServerMethod<TRequest, TResponse> continuation)
        {
            ExtractAndSetCorrelationId(context);
            await continuation(request, responseStream, context);
        }

        public override async Task DuplexStreamingServerHandler<TRequest, TResponse>(
            IAsyncStreamReader<TRequest> requestStream,
            IServerStreamWriter<TResponse> responseStream,
            ServerCallContext context,
            DuplexStreamingServerMethod<TRequest, TResponse> continuation)
        {
            ExtractAndSetCorrelationId(context);
            await continuation(requestStream, responseStream, context);
        }

        private void ExtractAndSetCorrelationId(ServerCallContext context)
        {
            var correlationId = context.RequestHeaders
                .FirstOrDefault(h => h.Key.Equals(CorrelationIdHeaderKey, StringComparison.OrdinalIgnoreCase))
                ?.Value;

            if (!string.IsNullOrWhiteSpace(correlationId))
            {
                _correlationIdProvider.Change(correlationId);
                _logger.LogDebug("Correlation ID set from gRPC metadata: {CorrelationId}", correlationId);
            }
            else
            {
                _logger.LogDebug("No correlation ID found in gRPC metadata, using ABP generated ID: {CorrelationId}",
                    _correlationIdProvider.Get());
            }
        }
    }

}
