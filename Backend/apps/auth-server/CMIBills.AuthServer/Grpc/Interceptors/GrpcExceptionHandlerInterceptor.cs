using Grpc.Core.Interceptors;
using Grpc.Core;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Validation;
using Volo.Abp;
using System.Text.Json;

namespace CMIBills.AuthServer.Grpc.Interceptors
{
    public class GrpcExceptionHandlerInterceptor : Interceptor
    {
        private readonly IExceptionToErrorInfoConverter _exceptionToErrorInfoConverter;
        private readonly ILogger<GrpcExceptionHandlerInterceptor> _logger;

        public GrpcExceptionHandlerInterceptor(
            IExceptionToErrorInfoConverter exceptionToErrorInfoConverter,
            ILogger<GrpcExceptionHandlerInterceptor> logger)

        {
            _exceptionToErrorInfoConverter = exceptionToErrorInfoConverter;
            _logger = logger;

        }

        public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
        {
            try
            {
                return await continuation(request, context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception in gRPC call");

                // Convert ABP exception into a structured error response
                var errorInfo = _exceptionToErrorInfoConverter.Convert(ex);

                // Convert the error into a structured error response
                var errorResponse = new
                {
                    Code = errorInfo.Code,
                    Message = errorInfo.Message,
                    Details = errorInfo.Details
                };

                var jsonError = JsonSerializer.Serialize(errorResponse);

                // Map ABP exception codes to gRPC status codes
                var grpcStatus = ex switch
                {
                    AbpAuthorizationException => StatusCode.PermissionDenied,
                    AbpValidationException => StatusCode.InvalidArgument,
                    ArgumentException => StatusCode.InvalidArgument,
                    BusinessException => StatusCode.FailedPrecondition,
                    EntityNotFoundException => StatusCode.NotFound,
                    NotImplementedException => StatusCode.Unimplemented,
                    _ => StatusCode.Internal
                };

                throw new RpcException(new Status(grpcStatus, jsonError));
            }
        }
    }
}
