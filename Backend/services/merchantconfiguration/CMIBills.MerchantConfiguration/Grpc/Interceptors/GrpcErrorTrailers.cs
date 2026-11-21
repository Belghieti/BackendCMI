using Grpc.Core;

namespace CMIBills.MerchantConfiguration.Grpc.Interceptors;

/// <summary>
/// The wire names under which a refusal's business error code travels between our services.
///
/// <para>
/// <b>Why a trailer and not the status detail.</b> Before this existed, the only channel for a code
/// was <see cref="Status.Detail"/>, which the interceptor filled with a JSON document. A caller then
/// had to parse a string out of an exception message to learn what happened, and in practice nobody
/// did: every client either re-threw the raw <see cref="RpcException"/> or replaced it with a
/// hand-written message, so the code was lost at the first hop and the caller's own HTTP layer
/// rendered <c>"code": null</c>. A trailer is a first-class metadata field, it survives the hop
/// untouched, and reading it is one call — so a client can re-raise the ORIGINAL code instead of
/// inventing a new one. The JSON detail is still written, unchanged, for anything already parsing it.
/// </para>
///
/// <para>
/// <b>Why this file is copied per service rather than shared.</b> These are wire constants, in the
/// same class as the <c>[EventName]</c> strings on the distributed-event contracts, which this repo
/// also keeps as a copy per service (AGENTS.md §6). Copying them keeps the error-contract fix
/// deployable on its own, without a <c>B3G.CMIBills.Shared</c> release and a version bump in four
/// services — two of which still sit on 0.0.1. The copies are identical by construction and a drift
/// test in each service asserts the literal values, so a divergence fails a build rather than
/// silently breaking a hop. Centralising them into the shared package is the follow-up once this has
/// proven itself in TEST; see the change spec.
/// </para>
///
/// <para>
/// gRPC metadata keys must be lower-case ASCII and must not end in <c>-bin</c> unless the value is
/// binary. Both keys below satisfy that.
/// </para>
/// </summary>
public static class GrpcErrorTrailers
{
    /// <summary>The business error code, e.g. <c>MC_PDV_OWNER_NOT_RESOLVED</c>. Absent when the
    /// refusal genuinely has no code — which is itself the thing this change is removing.</summary>
    public const string Code = "x-cmibills-error-code";

    /// <summary>The originating service, so a multi-hop failure names the hop that refused.</summary>
    public const string Origin = "x-cmibills-error-origin";

    /// <summary>Identifies this service in <see cref="Origin"/>.</summary>
    public const string ThisService = "merchantconfiguration";

    /// <summary>Trailers for a refusal, or an empty set when there is no code to carry.</summary>
    public static Metadata For(string? code, string origin = ThisService)
    {
        var trailers = new Metadata();

        if (!string.IsNullOrWhiteSpace(code))
        {
            trailers.Add(Code, code);
            trailers.Add(Origin, origin);
        }

        return trailers;
    }

    /// <summary>
    /// The business code a peer sent with a refusal, or <c>null</c>. Never throws: a peer that
    /// predates this change simply has no such trailer, and that has to read as "no code", not as a
    /// second failure on top of the first.
    /// </summary>
    public static string? ReadCode(RpcException exception)
    {
        var value = exception.Trailers?.GetValue(Code);

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    /// <summary>The service that refused, or <c>null</c> if the peer did not say.</summary>
    public static string? ReadOrigin(RpcException exception)
    {
        var value = exception.Trailers?.GetValue(Origin);

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
