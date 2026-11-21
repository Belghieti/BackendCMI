using CMIBills.MerchantConfiguration.Grpc.Interceptors;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.Grpc;

/// <summary>
/// The trailer keys are a WIRE contract between four services that each hold their own copy of
/// <see cref="GrpcErrorTrailers"/> — the same convention the distributed-event <c>[EventName]</c>
/// strings follow (AGENTS.md §6). A copy is only safe while the copies agree, and nothing in the
/// compiler checks that: rename the key here and every hop silently stops carrying a code again,
/// with no error anywhere, which is exactly the failure this whole change exists to remove.
///
/// <para>
/// So the literals are pinned here rather than compared to another constant. Comparing
/// <c>GrpcErrorTrailers.Code</c> to itself proves nothing; comparing it to the string that is on the
/// wire is the assertion. The identical file in <c>payment</c>, <c>posauthentication</c> and
/// <c>notification</c> pins the same two literals, so a rename fails a build in whichever service is
/// edited first.
/// </para>
///
/// <para>
/// If you are here because this test failed: you changed a value that four services and every
/// deployed peer agree on. Change it in all four, or do not change it.
/// </para>
/// </summary>
public class GrpcErrorTrailerDriftTests
{
    [Fact]
    public void The_error_code_trailer_key_is_the_one_every_service_writes_and_reads()
    {
        GrpcErrorTrailers.Code.ShouldBe("x-cmibills-error-code");
    }

    [Fact]
    public void The_origin_trailer_key_is_the_one_every_service_writes_and_reads()
    {
        GrpcErrorTrailers.Origin.ShouldBe("x-cmibills-error-origin");
    }

    [Fact]
    public void Trailer_keys_are_valid_gRPC_metadata_names()
    {
        // gRPC rejects a non-ASCII-lowercase key at runtime, and a key ending in "-bin" declares a
        // binary value these are not. Both would fail only on a live call, not in any unit test —
        // so they are asserted here instead of discovered on .132.
        foreach (var key in new[] { GrpcErrorTrailers.Code, GrpcErrorTrailers.Origin })
        {
            key.ShouldBe(key.ToLowerInvariant());
            key.EndsWith("-bin").ShouldBeFalse();
            key.ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void This_service_names_itself_as_the_origin()
    {
        GrpcErrorTrailers.ThisService.ShouldBe("merchantconfiguration");
    }

    [Fact]
    public void A_refusal_with_no_code_carries_no_trailers_at_all()
    {
        // "No code" must not become an empty-string code: a client checking for presence would then
        // read a code that says nothing, which is worse than reading none.
        GrpcErrorTrailers.For(null).Count.ShouldBe(0);
        GrpcErrorTrailers.For("").Count.ShouldBe(0);
        GrpcErrorTrailers.For("   ").Count.ShouldBe(0);
    }

    [Fact]
    public void A_refusal_with_a_code_carries_both_the_code_and_its_origin()
    {
        var trailers = GrpcErrorTrailers.For("MerchantConfiguration:Operator:NotFound");

        trailers.GetValue(GrpcErrorTrailers.Code).ShouldBe("MerchantConfiguration:Operator:NotFound");
        trailers.GetValue(GrpcErrorTrailers.Origin).ShouldBe("merchantconfiguration");
    }
}
