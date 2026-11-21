using Grpc.Core;
using Volo.Abp;

namespace CMIBills.Payment.Grpc.Interceptors;

/// <summary>
/// Turns another service's refusal into one of OUR error codes, on the near side of the hop.
///
/// <para>
/// <b>The problem this replaces.</b> Every gRPC client in this service ended
/// <c>catch (Exception ex) { _logger.LogError(...); throw; }</c>, which re-threw the raw
/// <see cref="RpcException"/> into Payment's own ABP HTTP pipeline. ABP has no idea what an
/// <see cref="RpcException"/> is, so it rendered <c>"code": null</c> and a <c>message</c> that was
/// the exception's <c>ToString()</c> — a status line wrapped around a JSON document wrapped around
/// the real error. That is the payload CMI's <c>CmiBillsClient#pushTokenToTpe</c> logged on
/// 2026-09-09, and nothing in it named the actual condition, which was a PDV pointing at an operator
/// that does not exist.
/// </para>
///
/// <para>
/// <b>Why the code raised is OURS, not the peer's.</b> A client of Payment branches on Payment's
/// vocabulary and Payment's HTTP status map decides its status; re-raising
/// <c>MerchantConfiguration:Operator:NotFound</c> here would answer ABP's default 403 for a
/// condition that is not an authorization verdict, and would leak another service's namespace into
/// our contract. So the caller names the code that fits ITS operation, and the peer's code travels
/// alongside in <c>Data["UpstreamCode"]</c>, where support can read it without a client depending
/// on it.
/// </para>
/// </summary>
public static class GrpcErrorTranslator
{
    /// <summary>Data key carrying the peer's own business code, when it sent one.</summary>
    public const string UpstreamCodeKey = "UpstreamCode";

    /// <summary>Data key naming the service that refused.</summary>
    public const string UpstreamServiceKey = "UpstreamService";

    /// <summary>Data key carrying the raw gRPC status, for support.</summary>
    public const string UpstreamStatusKey = "UpstreamGrpcStatus";

    /// <summary>
    /// The exception to throw in place of <paramref name="exception"/>.
    /// </summary>
    /// <param name="exception">What the peer answered.</param>
    /// <param name="notFoundCode">
    /// The code to raise when the peer says the thing does not exist. This is the caller's own code
    /// for its own operation — "no operator behind this PDV" is a different answer from "no bill with
    /// this reference", even though both arrive as <c>StatusCode.NotFound</c>.
    /// </param>
    /// <param name="unavailableCode">
    /// The code to raise for everything else — the peer broke, the peer is down, the deadline passed.
    /// The caller cannot fix any of those by sending a different request.
    /// </param>
    public static BusinessException Translate(
        RpcException exception,
        string notFoundCode,
        string unavailableCode = PaymentErrorCodes.PAYMENT_DIRECTORY_UNAVAILABLE)
    {
        var code = exception.StatusCode switch
        {
            // The peer looked and there is nothing there. That is an answer, not a failure.
            StatusCode.NotFound => notFoundCode,

            // We sent the peer something it could not use. Ours to fix, and a real defect on our
            // side rather than a bad request from our own caller — so it is not the NotFound code.
            StatusCode.InvalidArgument => PaymentErrorCodes.PAYMENT_DIRECTORY_REQUEST_REJECTED,

            _ => unavailableCode
        };

        var translated = new BusinessException(code)
            .WithData(UpstreamStatusKey, exception.StatusCode.ToString());

        var upstreamCode = GrpcErrorTrailers.ReadCode(exception);
        if (upstreamCode != null)
        {
            translated.WithData(UpstreamCodeKey, upstreamCode);
        }

        var origin = GrpcErrorTrailers.ReadOrigin(exception);
        if (origin != null)
        {
            translated.WithData(UpstreamServiceKey, origin);
        }

        return translated;
    }
}
