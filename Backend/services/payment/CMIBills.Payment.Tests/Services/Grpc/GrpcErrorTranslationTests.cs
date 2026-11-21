using System.Linq;
using System.Net;
using CMIBills.Payment.Grpc.Interceptors;
using Grpc.Core;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Grpc;

/// <summary>
/// What a caller of Payment is told when MerchantConfiguration refuses one of Payment's gRPC calls.
///
/// <para>
/// This is the near side of the incident of 2026-09-09. PDV <c>1488000001</c> on QA carried a
/// <c>ParentActorId</c> that names no operator, and <c>POST /api/payment/initiate</c> answered:
/// </para>
/// <code>
/// {"error":{"code":null,"message":"Status(StatusCode=\"Internal\", Detail=\"{\"Code\":null,
///  \"Message\":\"An internal error occurred during your request!\",\"Details\":null}\")", ...}}
/// </code>
/// <para>
/// Two separate faults produced that. The far side rewrote the handler's deliberate
/// <c>NotFound</c> to <c>Internal</c> (covered by the MerchantConfiguration interceptor tests). The
/// near side then re-threw the raw <see cref="RpcException"/> into Payment's ABP pipeline, which
/// rendered <c>code: null</c> and a stringified exception. These tests cover the near side.
/// </para>
/// </summary>
public class GrpcErrorTranslationTests
{
    private static RpcException PeerRefusal(
        StatusCode status,
        string? peerCode = null,
        string peerOrigin = "merchantconfiguration")
    {
        var trailers = new Metadata();
        if (peerCode != null)
        {
            trailers.Add(GrpcErrorTrailers.Code, peerCode);
            trailers.Add(GrpcErrorTrailers.Origin, peerOrigin);
        }

        return new RpcException(new Status(status, "detail from the peer"), trailers);
    }

    [Fact]
    public void A_missing_operator_becomes_our_own_code_not_a_null_one()
    {
        var refusal = PeerRefusal(StatusCode.NotFound, "MerchantConfiguration:Operator:NotFound");

        var translated = GrpcErrorTranslator.Translate(
            refusal, PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED);

        translated.Code.ShouldBe(PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED);
    }

    [Fact]
    public void The_peers_own_code_is_kept_for_support_without_leaking_into_our_contract()
    {
        var refusal = PeerRefusal(StatusCode.NotFound, "MerchantConfiguration:Operator:NotFound");

        var translated = GrpcErrorTranslator.Translate(
            refusal, PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED);

        translated.Data[GrpcErrorTranslator.UpstreamCodeKey]
            .ShouldBe("MerchantConfiguration:Operator:NotFound");
        translated.Data[GrpcErrorTranslator.UpstreamServiceKey]
            .ShouldBe("merchantconfiguration");
    }

    [Fact]
    public void A_peer_that_predates_the_trailer_still_translates_rather_than_throwing_again()
    {
        // During a rolling deploy one side is old. "No trailer" has to read as "no code", never as a
        // second failure stacked on the first.
        var refusal = PeerRefusal(StatusCode.NotFound, peerCode: null);

        var translated = GrpcErrorTranslator.Translate(
            refusal, PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED);

        translated.Code.ShouldBe(PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED);
        translated.Data.Contains(GrpcErrorTranslator.UpstreamCodeKey).ShouldBeFalse();
    }

    [Fact]
    public void A_peer_that_is_down_is_not_reported_as_a_missing_row()
    {
        // The distinction that matters to a retrying client: "there is no such operator" is final,
        // "the directory is down" is worth trying again.
        var refusal = PeerRefusal(StatusCode.Unavailable);

        var translated = GrpcErrorTranslator.Translate(
            refusal, PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED);

        translated.Code.ShouldBe(PaymentErrorCodes.PAYMENT_DIRECTORY_UNAVAILABLE);
    }

    [Fact]
    public void Our_own_malformed_request_is_not_blamed_on_our_caller()
    {
        var refusal = PeerRefusal(StatusCode.InvalidArgument);

        var translated = GrpcErrorTranslator.Translate(
            refusal, PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED);

        translated.Code.ShouldBe(PaymentErrorCodes.PAYMENT_DIRECTORY_REQUEST_REJECTED);
    }

    [Fact]
    public void No_translated_code_is_left_to_answer_the_default_403()
    {
        // A BusinessException whose code is absent from the map answers ABP's default 403
        // (DefaultHttpExceptionStatusCodeFinder). For these three that would read as "you are not
        // allowed" for a mis-provisioned row, a service outage, and a defect of our own.
        string[] raised =
        {
            PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED,
            PaymentErrorCodes.PAYMENT_DIRECTORY_UNAVAILABLE,
            PaymentErrorCodes.PAYMENT_DIRECTORY_REQUEST_REJECTED,
        };

        var unmapped = raised.Where(c => !PaymentErrorHttpStatusCodes.Map.ContainsKey(c)).ToList();

        unmapped.ShouldBeEmpty(
            "every code the gRPC translator can raise needs an explicit HTTP status; "
            + "unmapped: " + string.Join(", ", unmapped));
    }

    [Fact]
    public void The_directory_statuses_say_who_should_retry()
    {
        PaymentErrorHttpStatusCodes.Map[PaymentErrorCodes.PAYMENT_PDV_OWNER_NOT_RESOLVED]
            .ShouldBe(HttpStatusCode.BadRequest);
        PaymentErrorHttpStatusCodes.Map[PaymentErrorCodes.PAYMENT_DIRECTORY_UNAVAILABLE]
            .ShouldBe(HttpStatusCode.ServiceUnavailable);
        PaymentErrorHttpStatusCodes.Map[PaymentErrorCodes.PAYMENT_DIRECTORY_REQUEST_REJECTED]
            .ShouldBe(HttpStatusCode.InternalServerError);
    }
}
