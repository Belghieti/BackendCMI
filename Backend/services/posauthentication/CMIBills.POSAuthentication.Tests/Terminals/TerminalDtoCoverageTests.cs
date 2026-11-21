// ---------------------------------------------------------------------------------------------------
// Terminal side of the "field on the entity but missing from its DTO" class guard (2026-09-17 audit).
//
// Two decisions from the audit, pinned as tests:
//   1. Terminal.IsSoftPos was a READ-GAP - it drives the SoftPOS login path and the session clientType
//      but was invisible to the back office. It is now on TerminalDto (still create-derived, no write).
//   2. The three mode flags (Push/Extractive/DeclarativeModeActive) are REDUNDANT with ActorPaymentMode
//      and must stay OFF every write DTO - giving them a write path would create a second, conflicting
//      source of truth for mode enablement. This test fails if anyone adds them to a Terminal write DTO.
// ---------------------------------------------------------------------------------------------------

using System.Linq;
using System.Reflection;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.DtoCoverage
{
    public class TerminalDtoCoverageTests
    {
        private static bool HasProp(System.Type t, string name) =>
            t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Any(p => p.Name == name);

        [Fact]
        public void IsSoftPos_IsReadable_OnTheTerminalDto()
        {
            HasProp(typeof(TerminalDto), "IsSoftPos").ShouldBeTrue(
                "Terminal.IsSoftPos gates the SoftPOS login path and the session clientType; it must be " +
                "visible on the read DTO so the back office can tell a SoftPOS from a physical terminal.");
        }

        [Theory]
        [InlineData("PushModeActive")]
        [InlineData("ExtractiveModeActive")]
        [InlineData("DeclarativeModeActive")]
        public void ModeFlags_AreNotOnAnyTerminalWriteDto(string flag)
        {
            // Payment-mode enablement is configured through ActorPaymentMode (per actor x mode). These
            // columns are legacy/redundant. If one shows up on a write DTO, someone is about to create a
            // second source of truth - fail loudly and send them to ActorPaymentMode instead.
            HasProp(typeof(CreateTerminalWithActorDto), flag).ShouldBeFalse(
                $"{flag} must not be settable via CreateTerminalWithActorDto - configure modes through " +
                "ActorPaymentMode, not the redundant Terminal.*ModeActive columns.");
            HasProp(typeof(UpdateTerminalWithActorDto), flag).ShouldBeFalse(
                $"{flag} must not be settable via UpdateTerminalWithActorDto - configure modes through " +
                "ActorPaymentMode, not the redundant Terminal.*ModeActive columns.");
        }
    }
}
