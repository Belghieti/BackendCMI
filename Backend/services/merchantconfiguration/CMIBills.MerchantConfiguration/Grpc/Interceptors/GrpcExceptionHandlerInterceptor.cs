using Grpc.Core.Interceptors;
using Grpc.Core;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Validation;
using Volo.Abp;
using System.Text.Json;

namespace CMIBills.MerchantConfiguration.Grpc.Interceptors
{
    /// <summary>
    /// Turns an exception thrown by a gRPC handler into a status the caller can act on.
    ///
    /// <para>
    /// <b>The defect this file used to have.</b> The catch below was a single
    /// <c>catch (Exception ex)</c>, and <see cref="RpcException"/> is an <see cref="Exception"/>.
    /// ASP.NET Core translates an <see cref="RpcException"/> into a response status ABOVE the
    /// interceptor pipeline, so a handler's own deliberate refusal reached this catch first, missed
    /// every arm of the switch, and left as <c>StatusCode.Internal</c> with its detail replaced by
    /// ABP's generic message. Across the three hosted services the handlers throw 49 deliberate
    /// <see cref="RpcException"/>s carrying 19 <c>NotFound</c> and 18 <c>InvalidArgument</c>: all 37
    /// were reported to callers as server crashes. A caller that retries on 5xx and gives up on 4xx
    /// did the wrong thing on every one of them.
    /// </para>
    ///
    /// <para>
    /// <b>What it does now.</b> An <see cref="RpcException"/> is a decision the handler already made,
    /// so it is re-thrown untouched. Everything else is converted as before — the switch and the JSON
    /// detail are unchanged, so any consumer parsing that detail keeps working — with the business
    /// error code added as a response trailer (<see cref="GrpcErrorTrailers"/>) so the caller can
    /// re-raise the original code rather than invent one.
    /// </para>
    ///
    /// <para>
    /// <b>F-19 is untouched.</b> The message still comes from
    /// <see cref="IExceptionToErrorInfoConverter"/> under
    /// <c>SendExceptionsDetailsToClients = false</c>, so an unanticipated exception stays opaque.
    /// The code is what makes an ANTICIPATED refusal legible; the two are not in tension.
    /// </para>
    /// </summary>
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
            catch (RpcException)
            {
                // The handler chose this status and this detail on purpose. Rewriting it is exactly
                // the bug described above, so it leaves untouched. Logged at Debug, not Error: a
                // NotFound is a normal answer, and logging it as an error is what made the real
                // failures hard to find in the noise.
                _logger.LogDebug("gRPC handler refused the call with a deliberate status");
                throw;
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

                // The code rides a trailer as well as the JSON detail. The detail is kept verbatim
                // for backward compatibility; the trailer is what a caller can actually read back.
                var code = errorInfo.Code ?? (ex as IHasErrorCode)?.Code;

                throw new RpcException(new Status(grpcStatus, jsonError), GrpcErrorTrailers.For(code));
            }
        }
    }
}
