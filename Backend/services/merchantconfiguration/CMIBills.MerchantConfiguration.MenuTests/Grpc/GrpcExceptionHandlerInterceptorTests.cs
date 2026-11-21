using CMIBills.MerchantConfiguration.Grpc.Interceptors;
using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Domain.Entities;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Http;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.Grpc;

/// <summary>
/// What a gRPC caller is actually told when a handler refuses a call.
///
/// <para>
/// The interceptor is registered as a SERVER interceptor in every gRPC-hosting module
/// (<c>CMIBillsMerchantConfigurationModule.cs:660-665</c> and its three copies). ASP.NET Core
/// translates an <see cref="RpcException"/> into a response status ABOVE the interceptor pipeline,
/// so an interceptor that catches <see cref="Exception"/> sees a handler's own deliberate
/// <see cref="RpcException"/> first — and this one falls through its switch to
/// <c>StatusCode.Internal</c>. Every deliberate NotFound / InvalidArgument in the 49 handler throws
/// is therefore reported to the caller as a server crash.
/// </para>
///
/// <para>
/// These tests drive the interceptor directly rather than through a live server: the whole defect
/// lives in <c>UnaryServerHandler</c>'s catch block, and calling it is the smallest thing that can
/// tell the fixed version from the broken one.
/// </para>
/// </summary>
public class GrpcExceptionHandlerInterceptorTests
{
    private static GrpcExceptionHandlerInterceptor BuildInterceptor()
    {
        // The real converter honours SendExceptionsDetailsToClients = false, which is what blanks the
        // message in production. Substituting it keeps this test about the STATUS, not the message.
        var converter = Substitute.For<IExceptionToErrorInfoConverter>();
        converter
            .Convert(Arg.Any<Exception>(), Arg.Any<Action<AbpExceptionHandlingOptions>>())
            .Returns(call => new RemoteServiceErrorInfo(
                message: "An internal error occurred during your request!",
                code: null));

        return new GrpcExceptionHandlerInterceptor(
            converter,
            NullLogger<GrpcExceptionHandlerInterceptor>.Instance);
    }

    /// <summary>
    /// The smallest <see cref="ServerCallContext"/> that lets the interceptor run. Hand-written
    /// rather than taken from <c>Grpc.Core.Testing</c>: that helper lives in a package this project
    /// does not reference, and the interceptor touches none of these members anyway.
    /// </summary>
    private sealed class FakeServerCallContext : ServerCallContext
    {
        protected override string MethodCore => "/merchantconfig.MerchantConfigPublic/GetOperatorByActorId";
        protected override string HostCore => "test";
        protected override string PeerCore => "ipv4:127.0.0.1:0";
        protected override DateTime DeadlineCore => DateTime.UtcNow.AddMinutes(1);
        protected override Metadata RequestHeadersCore { get; } = new();
        protected override CancellationToken CancellationTokenCore => CancellationToken.None;
        protected override Metadata ResponseTrailersCore { get; } = new();
        protected override Status StatusCore { get; set; }
        protected override WriteOptions? WriteOptionsCore { get; set; }
        protected override AuthContext AuthContextCore { get; } =
            new(null, new Dictionary<string, List<AuthProperty>>());

        protected override ContextPropagationToken CreatePropagationTokenCore(
            ContextPropagationOptions? options) =>
            throw new NotSupportedException();

        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) =>
            Task.CompletedTask;
    }

    private static ServerCallContext CallContext() => new FakeServerCallContext();

    private static async Task<RpcException> CaptureAsync(Exception thrown)
    {
        var interceptor = BuildInterceptor();

        return await Should.ThrowAsync<RpcException>(async () =>
            await interceptor.UnaryServerHandler<string, string>(
                "request",
                CallContext(),
                (_, _) => throw thrown));
    }

    [Fact]
    public async Task A_handler_that_refuses_with_NotFound_must_reach_the_caller_as_NotFound()
    {
        // MerchantConfigGrpcService.GetOperatorByActorId:186-191 throws exactly this when the PDV's
        // ParentActorId names an operator that does not exist — the QA incident of 2026-09-09.
        var refusal = new RpcException(
            new Status(StatusCode.NotFound, "Operator with ActorId 3fa85f64-… not found"));

        var observed = await CaptureAsync(refusal);

        observed.StatusCode.ShouldBe(
            StatusCode.NotFound,
            "a deliberate refusal must not be reported to the caller as a server crash");
    }

    [Fact]
    public async Task A_handler_that_refuses_with_InvalidArgument_must_reach_the_caller_as_InvalidArgument()
    {
        var refusal = new RpcException(new Status(StatusCode.InvalidArgument, "Invalid Actor ID"));

        var observed = await CaptureAsync(refusal);

        observed.StatusCode.ShouldBe(StatusCode.InvalidArgument);
    }

    [Fact]
    public async Task A_handlers_own_detail_text_survives_the_interceptor()
    {
        var refusal = new RpcException(new Status(StatusCode.NotFound, "Biller with code 42 not found"));

        var observed = await CaptureAsync(refusal);

        observed.Status.Detail.ShouldContain("Biller with code 42 not found");
    }

    [Fact]
    public async Task A_business_exception_still_carries_its_code_to_the_caller()
    {
        // BusinessException => FailedPrecondition collapses every business error to one status, so the
        // CODE is the only thing left that identifies the refusal. It has to survive the hop.
        var refusal = new BusinessException("MC_PDV_OWNER_NOT_RESOLVED");

        var observed = await CaptureAsync(refusal);

        observed.Trailers.GetValue(GrpcErrorTrailers.Code)
            .ShouldBe("MC_PDV_OWNER_NOT_RESOLVED",
                "a caller re-raising this on the far side needs the original code, not a JSON blob");
    }

    [Fact]
    public async Task An_unexpected_exception_is_still_Internal_and_still_says_nothing()
    {
        // F-19 must not regress: an exception we did not anticipate stays opaque to the caller.
        var observed = await CaptureAsync(new InvalidOperationException("connection string is …"));

        observed.StatusCode.ShouldBe(StatusCode.Internal);
        observed.Status.Detail.ShouldNotContain("connection string");
    }

    [Fact]
    public async Task An_entity_not_found_is_mapped_to_NotFound_as_before()
    {
        var observed = await CaptureAsync(new EntityNotFoundException(typeof(object)));

        observed.StatusCode.ShouldBe(StatusCode.NotFound);
    }
}
