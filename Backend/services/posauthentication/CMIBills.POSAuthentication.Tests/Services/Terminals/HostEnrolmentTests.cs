// ---------------------------------------------------------------------------------------------
//  EPIC 4 - S4.1 (dual-shape verify-reference) and S4.2 (all-or-nothing binding), through the real
//  TerminalsAppService.VerifyTerminalAsync.
//
//  The safety property this whole story rests on is negative: with no `hostedTerminals` array the
//  method must behave exactly as it did before Epic 4 existed. That property is pinned by
//  VerifyReferenceEnrolmentCharacterizationTests, which is UNTOUCHED by this story; the two tests
//  at the top of this file restate it locally so a reader of the new behaviour can see where the
//  fork is without opening the other file.
//
//  What the rest pins, in order of how much it would cost to get wrong:
//    * a box is identified by the hardware serial app2app reports (D0), not by a terminal code a
//      host does not really have;
//    * a merchant declared by a box must actually be bound to THAT box - the check without which
//      any box could name any hosted terminal in the country;
//    * one bad entry writes nothing at all, asserted against the rows rather than the call log;
//    * enrolment never binds, re-binds or unbinds anything, so it is idempotent and an entry
//      dropped from a later array keeps its merchant.
//
//  HARNESS NOTE 1: VerifyTerminalAsync looks terminals up with FirstOrDefaultAsync(predicate), an
//  EXTENSION on IRepository that cannot be stubbed. It resolves to
//      repository.AsyncExecuter.FirstOrDefaultAsync((await repository.GetQueryableAsync()).Where(p))
//  so the harness controls GetQueryableAsync() plus a REAL AsyncQueryableExecuter instead.
//
//  HARNESS NOTE 2: MerchantConfigService is a CONCRETE ApplicationService with non-virtual methods.
//  A REAL one is built over a substituted generated gRPC client. GetPdvByCodeResponse is a protobuf
//  message with value equality and no field this test needs, so the answer cannot be keyed off the
//  response object: the stub records the code it was asked for and the IObjectMapper answers from
//  that. Enrolment resolves its PDVs strictly sequentially, so the last-code-wins hand-off is safe.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using CMIBills.MerchantConfiguration;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Grpc.InBound.Servcies;
using CMIBills.POSAuthentication.ObjectMapping;
using CMIBills.POSAuthentication.Services.Dtos.Actors;
using CMIBills.POSAuthentication.Services.Dtos.Authentication;
using CMIBills.POSAuthentication.Services.Dtos.MerchantConfig;
using CMIBills.POSAuthentication.Terminals;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Linq;
using Volo.Abp.ObjectMapping;
using Xunit;
using McClient = CMIBills.MerchantConfiguration.MerchantConfigPublic.MerchantConfigPublicClient;
using ValidationContext = System.ComponentModel.DataAnnotations.ValidationContext;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class HostEnrolmentTests
    {
        private readonly HostEnrolmentHarness _h = new();

        /// <summary>
        /// The PublicKey column of a box the back office has provisioned but that has never enrolled.
        ///
        /// <para>
        /// CHANGED BY D1. Every test below that is about the enrolment WRITE used to seed its row with
        /// "OLD-KEY" and assert the key was replaced, because enrolment replaced it unconditionally -
        /// which is the defect D1 closes (anyone able to compute the imprint could install their own
        /// key on an anonymous route). Enrolment now BINDS on first use and refuses a different key,
        /// so those rows start un-enrolled, which is the state a provisioned box is actually in the
        /// first time it calls. Every assertion in those tests is unchanged; only the starting state
        /// is. The tests that seed "OLD-KEY" and assert it survives are refusals for other reasons and
        /// are untouched.
        /// </para>
        /// </summary>
        private const string NotYetEnrolled = "";

        private static readonly Guid MerchantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid MerchantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        private static readonly Guid MerchantC = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

        // =========================================================== S4.1 the fork, and the old shape

        /// <summary>
        /// No array => the single-terminal path, byte for byte. A standalone terminal enrols exactly
        /// as it always has: one PDV, it must match, the public key is written and nothing else is.
        /// </summary>
        [Fact]
        public async Task Enrolment_WithNoHostedArray_IsStillTheSingleTerminalPath()
        {
            var terminal = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: NotYetEnrolled);
            _h.GivenPdv("PDV-A", MerchantA);

            var request = _h.Request(terminal, publicKey: "NEW-KEY", pdvCode: "PDV-A");
            request.DeclaresHostedTerminals.ShouldBeFalse();

            var dto = await _h.Sut.VerifyTerminalAsync(request);

            dto.ExternalTerminalId.ShouldBe("TRM-001");
            dto.HostedTerminals.ShouldBeEmpty();
            terminal.PublicKey.ShouldBe("NEW-KEY");
            _h.Updated.ShouldHaveSingleItem().ShouldBeSameAs(terminal);
        }

        /// <summary>
        /// The land mine, stated as a fact rather than a comment: a HOST sent through the OLD shape
        /// is refused, because that path compares the row's merchant to the resolved PDV and a host
        /// has no merchant. The array is not a convenience for a box - it is the only shape a box has.
        /// </summary>
        [Fact]
        public async Task Enrolment_AHostSentThroughTheOldShape_IsRefused_BecauseAHostHasNoMerchant()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: "OLD-KEY");
            _h.GivenPdv("PDV-A", MerchantA);

            host.PdvId.ShouldBeNull();

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.VerifyTerminalAsync(_h.Request(host, publicKey: "NEW-KEY", pdvCode: "PDV-A")));

            ex.Code.ShouldBe("INVALID_PDV_ASSOCIATION");
            host.PublicKey.ShouldBe("OLD-KEY");
            _h.Updated.ShouldBeEmpty();
        }

        // =========================================================== S4.1 identifying the box (D0)

        /// <summary>
        /// D0: app2app reports the serial, so the serial identifies the box. Proven the only way that
        /// means anything - by pointing TerminalCode at a DIFFERENT existing row and watching the
        /// write land on the serial's row instead.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_IdentifiesTheBoxByItsSerialNumber_NotByTheTerminalCode()
        {
            var decoy = _h.GivenStandaloneTerminal("TRM-DECOY", MerchantB, serialNumber: "SN-DECOY", publicKey: "DECOY-KEY");
            var host = _h.GivenHost("SN-HOST", publicKey: NotYetEnrolled);

            var request = _h.Request(host, publicKey: "NEW-KEY", hosted: Array.Empty<(string, string)>());
            request.SerialNumber = "SN-HOST";
            request.TerminalCode = "TRM-DECOY";

            var dto = await _h.Sut.VerifyTerminalAsync(request);

            dto.Id.ShouldBe(host.Id);
            host.PublicKey.ShouldBe("NEW-KEY");
            decoy.PublicKey.ShouldBe("DECOY-KEY");
            _h.Updated.ShouldHaveSingleItem().ShouldBeSameAs(host);
        }

        /// <summary>Blank serial falls back to the terminal code, which is the host's derived DEV- code.</summary>
        [Fact]
        public async Task Enrolment_HostShape_WithNoSerialNumber_FallsBackToTheTerminalCode()
        {
            var host = _h.GivenHost("SN-HOST", externalTerminalId: "DEV-SN-HOST", publicKey: NotYetEnrolled);

            var request = _h.Request(host, publicKey: "NEW-KEY", hosted: Array.Empty<(string, string)>());
            request.SerialNumber = null;
            request.TerminalCode = "DEV-SN-HOST";

            var dto = await _h.Sut.VerifyTerminalAsync(request);

            dto.Id.ShouldBe(host.Id);
            host.PublicKey.ShouldBe("NEW-KEY");
        }

        /// <summary>
        /// A blank serial must FALL BACK, never match: hosted rows and un-provisioned SoftPOS rows all
        /// carry an empty SerialNumber, so treating "" as a lookup key would hand the enrolling box an
        /// arbitrary row.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_WithABlankSerialNumber_DoesNotMatchTheEmptySerialRows()
        {
            var host = _h.GivenHost("SN-HOST", externalTerminalId: "DEV-SN-HOST", publicKey: NotYetEnrolled);
            var merchant = _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            merchant.SerialNumber.ShouldBe(string.Empty);

            var request = _h.Request(host, publicKey: "NEW-KEY", hosted: Array.Empty<(string, string)>());
            request.SerialNumber = "   ";
            request.TerminalCode = "DEV-SN-HOST";

            var dto = await _h.Sut.VerifyTerminalAsync(request);

            dto.Id.ShouldBe(host.Id);
            merchant.PublicKey.ShouldBe("HOSTED-KEY");
        }

        [Fact]
        public async Task Enrolment_HostShape_UnknownSerialNumber_ThrowsTerminalNotFoundCarryingTheSerial()
        {
            _h.GivenHost("SN-HOST");

            var request = _h.Request(publicKey: "NEW-KEY", imprint: "anything", hosted: Array.Empty<(string, string)>());
            request.SerialNumber = "SN-NOT-A-BOX-WE-KNOW";

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(request));

            ex.Code.ShouldBe("TERMINAL_NOT_FOUND");
            _h.DataOf(ex).ShouldBe(new Dictionary<string, object?> { ["SerialNumber"] = "SN-NOT-A-BOX-WE-KNOW" });
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>A Standalone row cannot pretend to be a box, even with a perfectly good imprint.</summary>
        [Fact]
        public async Task Enrolment_HostShape_OnAStandaloneTerminal_ThrowsTerminalIsNotAHost()
        {
            var standalone = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001", publicKey: "OLD-KEY");
            var realHost = _h.GivenHost("SN-HOST");
            _h.GivenHostedTerminal(realHost, "TRM-A", MerchantA);
            _h.GivenPdv("PDV-A", MerchantA);

            var request = _h.Request(standalone, publicKey: "NEW-KEY", hosted: new[] { ("TRM-A", "PDV-A") });
            request.SerialNumber = "SN-001";

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(request));

            ex.Code.ShouldBe("TERMINAL_IS_NOT_A_HOST");

            // The refusal names the code the caller already sent and nothing else — see
            // Enrolment_HostShape_TheRoleIsNotDisclosedToACallerThatCannotProveTheHardware below.
            _h.DataOf(ex).ShouldBe(new Dictionary<string, object?> { ["TerminalCode"] = "TRM-001" });
            standalone.PublicKey.ShouldBe("OLD-KEY");
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// verify-reference is an ANONYMOUS route. TERMINAL_IS_NOT_A_HOST used to be raised BEFORE the
        /// imprint check and to carry the row's Role, so any caller could POST a code with a garbage
        /// imprint and read that row's role back without proving anything. The imprint now comes first:
        /// a caller that cannot prove it holds the hardware learns only that the imprint was wrong.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_TheRoleIsNotDisclosedToACallerThatCannotProveTheHardware()
        {
            var standalone = _h.GivenStandaloneTerminal("TRM-001", MerchantA, serialNumber: "SN-001");

            var request = _h.Request(standalone, publicKey: "NEW-KEY", imprint: "garbage",
                hosted: Array.Empty<(string, string)>());
            request.SerialNumber = "SN-001";

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(request));

            ex.Code.ShouldBe("INVALID_TERMINAL_IMPRINT");
            _h.DataOf(ex).Keys.ShouldNotContain("Role");
            _h.Updated.ShouldBeEmpty();
        }

        // ==================================================== the box has to still be in service (S4.1)

        /// <summary>
        /// The single-terminal shape refuses a disabled merchant with PDV_NOT_ACTIVE. A box has no PDV,
        /// so that check has nothing to run against and the host leg had NO activity gate at all: a
        /// decommissioned box could still enrol and overwrite its own PublicKey. It could not then log
        /// in (initiate-auth re-checks the Actor), but the key write had already happened.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_ADisabledBox_IsRefused_AndItsKeyIsNotOverwritten()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: "OLD-KEY");
            _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            _h.GivenPdv("PDV-A", MerchantA);
            _h.GivenCompanionActorDisabled(host);

            var request = _h.Request(host, publicKey: "NEW-KEY", hosted: new[] { ("TRM-A", "PDV-A") });

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(request));

            ex.Code.ShouldBe("TERMINAL_ACTOR_NOT_ACTIVE");
            _h.DataOf(ex).ShouldBe(new Dictionary<string, object?> { ["TerminalCode"] = "DEV-SN-HOST" });

            host.PublicKey.ShouldBe("OLD-KEY");
            _h.Updated.ShouldBeEmpty();

            // Refused before the merchants are resolved: a disabled box is not told what it carries.
            _h.RequestedPdvCodes.ShouldBeEmpty();
        }

        /// <summary>
        /// ...and only for a DEFINITELY disabled box. Fail-OPEN on any failure to resolve the Actor is
        /// the same rule authentication's step 1.5 follows, and it is what stops a MerchantConfiguration
        /// outage from making every box in the field un-enrollable.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_WhenTheActorCannotBeResolved_EnrolmentProceeds()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: NotYetEnrolled);
            _h.GivenActorLookupIsUnavailable();

            var request = _h.Request(host, publicKey: "NEW-KEY", hosted: Array.Empty<(string, string)>());

            var dto = await _h.Sut.VerifyTerminalAsync(request);

            dto.Id.ShouldBe(host.Id);
            host.PublicKey.ShouldBe("NEW-KEY");
            _h.RequestedActorIds.ShouldBe(new[] { host.ActorId.ToString() });
        }

        /// <summary>
        /// An active box is not slowed down or changed by the gate: the happy path still writes the key.
        /// Without this, "disabled is refused" could be satisfied by refusing everything.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_AnActiveBox_StillEnrols_AndItsActorIsTheOneChecked()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: NotYetEnrolled);

            await _h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "NEW-KEY", hosted: Array.Empty<(string, string)>()));

            host.PublicKey.ShouldBe("NEW-KEY");
            _h.RequestedActorIds.ShouldBe(new[] { host.ActorId.ToString() });
        }

        // ============================================ a hosted row is not enrollable at all (S4.1)

        /// <summary>
        /// A HOSTED row sent through the SINGLE-TERMINAL shape. It passes the PDV association check
        /// honestly — it really does have that PDV — and used to be stopped only by
        /// GenerateHardwareImprint throwing on the empty serial ApplyHostedShapeAsync gave it, folded
        /// into UNEXPECTED_ERROR by the outer catch. That is an accident of the imprint helper, not a
        /// rule. The refusal is now explicit and named.
        /// </summary>
        [Fact]
        public async Task Enrolment_OldShape_OnAHostedRow_IsRefusedForBeingHosted_NotForItsEmptySerial()
        {
            var host = _h.GivenHost("SN-HOST");
            var hosted = _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            _h.GivenPdv("PDV-A", MerchantA);

            // A serial and a matching imprint, so the refusal cannot be explained by the empty serial
            // a hosted row normally carries: it is about the ROLE.
            hosted.SerialNumber = "SN-SOMEHOW-SET";
            hosted.MacAddress = "AA:BB:CC:DD:EE:FF";

            var request = _h.Request(hosted, publicKey: "NEW-KEY", pdvCode: "PDV-A");

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(request));

            ex.Code.ShouldBe("TERMINAL_IS_HOSTED");
            _h.DataOf(ex).ShouldBe(new Dictionary<string, object?>
            {
                ["TerminalCode"] = "TRM-A",
                ["HostTerminalId"] = host.Id
            });
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// The box proves it is the box before it is told anything. A wrong imprint is refused without
        /// a single PDV being resolved, so the endpoint cannot be used to enumerate which merchants a
        /// given box carries.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_WrongImprint_IsRefusedBeforeAnyMerchantIsLookedUp()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: "OLD-KEY");
            _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            _h.GivenPdv("PDV-A", MerchantA);

            var request = _h.Request(host, publicKey: "NEW-KEY", imprint: "not-the-imprint",
                hosted: new[] { ("TRM-A", "PDV-A") });

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(request));

            ex.Code.ShouldBe("INVALID_TERMINAL_IMPRINT");
            _h.DataOf(ex).ShouldBe(new Dictionary<string, object?> { ["TerminalCode"] = "DEV-SN-HOST" });

            _h.RequestedPdvCodes.ShouldBeEmpty();
            host.PublicKey.ShouldBe("OLD-KEY");
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// A host has no merchant, so the top-level PdvCode is not read in this shape. Pinned rather
        /// than left implicit: "the server ignores this field" is only safe if something fails when it
        /// stops being true.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_DoesNotReadTheTopLevelPdvCode()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: NotYetEnrolled);
            _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            _h.GivenPdv("PDV-A", MerchantA);

            var request = _h.Request(host, publicKey: "NEW-KEY", hosted: new[] { ("TRM-A", "PDV-A") });
            request.PdvCode = "PDV-THAT-DOES-NOT-EXIST";

            await _h.Sut.VerifyTerminalAsync(request);

            // Only the entry's code was ever resolved.
            _h.RequestedPdvCodes.ShouldBe(new[] { "PDV-A" });
            host.PublicKey.ShouldBe("NEW-KEY");
        }

        /// <summary>A provisioned but unsold box: an EMPTY array is a statement, not an omission.</summary>
        [Fact]
        public async Task Enrolment_HostShape_WithAnEmptyArray_EnrolsTheBoxWithNoMerchants()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: NotYetEnrolled);

            var request = _h.Request(host, publicKey: "NEW-KEY", hosted: Array.Empty<(string, string)>());
            request.DeclaresHostedTerminals.ShouldBeTrue();

            var dto = await _h.Sut.VerifyTerminalAsync(request);

            dto.Id.ShouldBe(host.Id);
            dto.HostedTerminals.ShouldBeEmpty();
            host.PublicKey.ShouldBe("NEW-KEY");
            _h.RequestedPdvCodes.ShouldBeEmpty();
        }

        /// <summary>
        /// The happy path. One write, on the host, of the public key only; the merchants come back in
        /// the order they were declared and none of them is touched.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_HappyPath_WritesOnlyTheHostsKey_AndReturnsTheHostPlusItsMerchants()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: NotYetEnrolled);
            var merchantA = _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            var merchantB = _h.GivenHostedTerminal(host, "TRM-B", MerchantB);
            _h.GivenPdv("PDV-A", MerchantA);
            _h.GivenPdv("PDV-B", MerchantB);

            var dto = await _h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "NEW-KEY", hosted: new[] { ("TRM-B", "PDV-B"), ("TRM-A", "PDV-A") }));

            dto.Id.ShouldBe(host.Id);
            dto.PublicKey.ShouldBe("NEW-KEY");
            dto.Role.ShouldBe(TerminalRole.Host);

            // Declared order, not creation order.
            dto.HostedTerminals.Select(t => t.ExternalTerminalId).ShouldBe(new[] { "TRM-B", "TRM-A" });
            dto.HostedTerminals.Select(t => t.Role).ShouldAllBe(r => r == TerminalRole.Hosted);

            host.PublicKey.ShouldBe("NEW-KEY");
            merchantA.PublicKey.ShouldBe("HOSTED-KEY");
            merchantB.PublicKey.ShouldBe("HOSTED-KEY");
            _h.Updated.ShouldHaveSingleItem().ShouldBeSameAs(host);
            _h.Rows.Count.ShouldBe(3);
        }

        // ============================================================ S4.2 the four distinct refusals

        [Fact]
        public async Task Enrolment_HostShape_DeclaringATerminalCodeNobodyKnows_ThrowsHostedTerminalNotFound()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: "OLD-KEY");
            _h.GivenPdv("PDV-A", MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "NEW-KEY", hosted: new[] { ("TRM-GHOST", "PDV-A") })));

            ex.Code.ShouldBe("HOSTED_TERMINAL_NOT_FOUND");
            _h.DataOf(ex).ShouldBe(new Dictionary<string, object?> { ["TerminalCode"] = "TRM-GHOST" });
            host.PublicKey.ShouldBe("OLD-KEY");
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// THE check. Without it a box could name a merchant that stands on somebody else's hardware
        /// and be handed its enrolment.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_DeclaringAMerchantThatStandsOnAnotherBox_IsRefused()
        {
            var thisBox = _h.GivenHost("SN-HOST", externalTerminalId: "DEV-SN-HOST", publicKey: "OLD-KEY");
            var otherBox = _h.GivenHost("SN-OTHER", externalTerminalId: "DEV-SN-OTHER");
            var somebodyElsesMerchant = _h.GivenHostedTerminal(otherBox, "TRM-A", MerchantA);
            _h.GivenPdv("PDV-A", MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(thisBox, publicKey: "NEW-KEY", hosted: new[] { ("TRM-A", "PDV-A") })));

            ex.Code.ShouldBe("HOSTED_TERMINAL_ON_ANOTHER_HOST");
            _h.DataOf(ex).ShouldBe(new Dictionary<string, object?>
            {
                ["TerminalCode"] = "TRM-A",
                ["HostTerminalCode"] = "DEV-SN-HOST",
                ["Role"] = "Hosted"
            });

            // The merchant stays exactly where the back office put it.
            somebodyElsesMerchant.ParentTerminalId.ShouldBe(otherBox.Id);
            thisBox.PublicKey.ShouldBe("OLD-KEY");
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>A Standalone row named in the array is refused by the same rule, and Role says why.</summary>
        [Fact]
        public async Task Enrolment_HostShape_DeclaringAStandaloneTerminal_IsRefusedByTheSameRule()
        {
            var host = _h.GivenHost("SN-HOST", externalTerminalId: "DEV-SN-HOST", publicKey: "OLD-KEY");
            var standalone = _h.GivenStandaloneTerminal("TRM-A", MerchantA, serialNumber: "SN-A");
            _h.GivenPdv("PDV-A", MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "NEW-KEY", hosted: new[] { ("TRM-A", "PDV-A") })));

            ex.Code.ShouldBe("HOSTED_TERMINAL_ON_ANOTHER_HOST");
            ex.Data["Role"].ShouldBe("Standalone");
            standalone.ParentTerminalId.ShouldBeNull();
            _h.Updated.ShouldBeEmpty();
        }

        [Fact]
        public async Task Enrolment_HostShape_DeclaringTheWrongPdvForAMerchant_ThrowsHostedInvalidPdvAssociation()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: "OLD-KEY");
            _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            _h.GivenPdv("PDV-B", MerchantB); // resolves, active, but to a DIFFERENT actor

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "NEW-KEY", hosted: new[] { ("TRM-A", "PDV-B") })));

            ex.Code.ShouldBe("HOSTED_INVALID_PDV_ASSOCIATION");
            _h.DataOf(ex).ShouldBe(new Dictionary<string, object?>
            {
                ["TerminalCode"] = "TRM-A",
                ["PdvCode"] = "PDV-B"
            });
            host.PublicKey.ShouldBe("OLD-KEY");
            _h.Updated.ShouldBeEmpty();
        }

        [Fact]
        public async Task Enrolment_HostShape_DeclaringADisabledMerchant_ThrowsHostedPdvNotActive()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: "OLD-KEY");
            _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            _h.GivenPdv("PDV-A", MerchantA, isActive: false);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "NEW-KEY", hosted: new[] { ("TRM-A", "PDV-A") })));

            ex.Code.ShouldBe("HOSTED_PDV_NOT_ACTIVE");
            _h.DataOf(ex).ShouldBe(new Dictionary<string, object?>
            {
                ["TerminalCode"] = "TRM-A",
                ["PdvCode"] = "PDV-A"
            });
            host.PublicKey.ShouldBe("OLD-KEY");
            _h.Updated.ShouldBeEmpty();
        }

        [Fact]
        public async Task Enrolment_HostShape_UnknownPdvCode_ThrowsHostedPdvNotFound()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: "OLD-KEY");
            _h.GivenHostedTerminal(host, "TRM-A", MerchantA);

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "NEW-KEY", hosted: new[] { ("TRM-A", "PDV-NOPE") })));

            ex.Code.ShouldBe("HOSTED_PDV_NOT_FOUND");
            _h.DataOf(ex).ShouldBe(new Dictionary<string, object?>
            {
                ["TerminalCode"] = "TRM-A",
                ["PdvCode"] = "PDV-NOPE"
            });
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// A MerchantConfig outage during enrolment is a refusal, not a partial enrolment: the box
        /// keeps its old key and can retry.
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_MerchantConfigUnreachable_ThrowsHostedPdvResolutionErrorAndWritesNothing()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: "OLD-KEY");
            _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            _h.GivenPdvLookupIsUnavailable("PDV-A");

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "NEW-KEY", hosted: new[] { ("TRM-A", "PDV-A") })));

            ex.Code.ShouldBe("HOSTED_PDV_RESOLUTION_ERROR");
            ex.Data["TerminalCode"].ShouldBe("TRM-A");
            ex.Data["PdvCode"].ShouldBe("PDV-A");
            ex.Data["Error"]!.ToString()!.ShouldContain("merchantconfig is down");

            host.PublicKey.ShouldBe("OLD-KEY");
            _h.Updated.ShouldBeEmpty();
        }

        // ============================================================ S4.2 all-or-nothing, on the rows

        /// <summary>
        /// The property S4.2 actually asks for: entries 1 and 2 validate perfectly, entry 3 does not,
        /// and the database is untouched. Asserted on the ROWS - every public key still holds the
        /// value it had before the request - not merely on "UpdateAsync was not called".
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_OneBadEntryAmongGoodOnes_LeavesEveryRowExactlyAsItWas()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: "OLD-KEY");
            var merchantA = _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            var merchantB = _h.GivenHostedTerminal(host, "TRM-B", MerchantB);
            var merchantC = _h.GivenHostedTerminal(host, "TRM-C", MerchantC);
            _h.GivenPdv("PDV-A", MerchantA);
            _h.GivenPdv("PDV-B", MerchantB);
            _h.GivenPdv("PDV-C", MerchantB); // C's row says MerchantC; the PDV resolves to MerchantB

            var before = _h.SnapshotRows();

            var ex = await Should.ThrowAsync<BusinessException>(_h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "NEW-KEY",
                    hosted: new[] { ("TRM-A", "PDV-A"), ("TRM-B", "PDV-B"), ("TRM-C", "PDV-C") })));

            ex.Code.ShouldBe("HOSTED_INVALID_PDV_ASSOCIATION");
            ex.Data["TerminalCode"].ShouldBe("TRM-C");

            // The first two really were validated before the third failed...
            _h.RequestedPdvCodes.ShouldBe(new[] { "PDV-A", "PDV-B", "PDV-C" });

            // ...and none of that reached the database.
            _h.SnapshotRows().ShouldBe(before);
            host.PublicKey.ShouldBe("OLD-KEY");
            merchantA.ParentTerminalId.ShouldBe(host.Id);
            merchantB.ParentTerminalId.ShouldBe(host.Id);
            merchantC.ParentTerminalId.ShouldBe(host.Id);
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>Re-enrolling with the same declaration lands the box in the same state, twice.</summary>
        [Fact]
        public async Task Enrolment_HostShape_ReEnrolmentWithTheSameArray_IsIdempotent()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: NotYetEnrolled);
            var merchantA = _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            var merchantB = _h.GivenHostedTerminal(host, "TRM-B", MerchantB);
            _h.GivenPdv("PDV-A", MerchantA);
            _h.GivenPdv("PDV-B", MerchantB);

            var declaration = new[] { ("TRM-A", "PDV-A"), ("TRM-B", "PDV-B") };

            var first = await _h.Sut.VerifyTerminalAsync(_h.Request(host, publicKey: "KEY-1", hosted: declaration));
            var afterFirst = _h.SnapshotRows();

            var second = await _h.Sut.VerifyTerminalAsync(_h.Request(host, publicKey: "KEY-1", hosted: declaration));

            _h.SnapshotRows().ShouldBe(afterFirst);
            second.Id.ShouldBe(first.Id);
            second.HostedTerminals.Select(t => t.ExternalTerminalId)
                  .ShouldBe(first.HostedTerminals.Select(t => t.ExternalTerminalId));

            host.PublicKey.ShouldBe("KEY-1");
            merchantA.ParentTerminalId.ShouldBe(host.Id);
            merchantB.ParentTerminalId.ShouldBe(host.Id);
            _h.Rows.Count.ShouldBe(3);
        }

        /// <summary>
        /// Unbinding is a back-office action and enrolment is not one. A merchant left out of a later
        /// declaration keeps its host and its PDV, and the very next full declaration finds it again.
        ///
        /// <para>
        /// CHANGED BY D1, in the seed only: the three calls used to present KEY-1, KEY-2 and KEY-3, and
        /// a box no longer gets to change its key by re-enrolling. It is the same box, so it presents
        /// the same key each time - which is what a real box does. What the test is about, the
        /// merchants, is untouched.
        /// </para>
        /// </summary>
        [Fact]
        public async Task Enrolment_HostShape_AMerchantDroppedFromALaterArray_IsNotUnbound()
        {
            var host = _h.GivenHost("SN-HOST", publicKey: NotYetEnrolled);
            var merchantA = _h.GivenHostedTerminal(host, "TRM-A", MerchantA);
            var merchantB = _h.GivenHostedTerminal(host, "TRM-B", MerchantB);
            _h.GivenPdv("PDV-A", MerchantA);
            _h.GivenPdv("PDV-B", MerchantB);

            await _h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "THE-BOXES-KEY", hosted: new[] { ("TRM-A", "PDV-A"), ("TRM-B", "PDV-B") }));

            await _h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "THE-BOXES-KEY", hosted: new[] { ("TRM-A", "PDV-A") }));

            merchantB.IsDeleted.ShouldBeFalse();
            merchantB.ParentTerminalId.ShouldBe(host.Id);
            merchantB.PdvId.ShouldBe(MerchantB);

            // And it is still declarable: nothing about the box changed for it.
            var back = await _h.Sut.VerifyTerminalAsync(
                _h.Request(host, publicKey: "THE-BOXES-KEY", hosted: new[] { ("TRM-A", "PDV-A"), ("TRM-B", "PDV-B") }));

            back.HostedTerminals.Select(t => t.ExternalTerminalId).ShouldBe(new[] { "TRM-A", "TRM-B" });
            merchantA.ParentTerminalId.ShouldBe(host.Id);
        }

        // ============================================================ S4.1 the request contract itself

        [Fact]
        public void Request_InTheSingleTerminalShape_StillRequiresAPdvCode()
        {
            var request = new TerminalVerificationRequestDto
            {
                TerminalCode = "TRM-001",
                Imprint = "i",
                PublicKey = "k"
            };

            request.DeclaresHostedTerminals.ShouldBeFalse();

            var results = request.Validate(new ValidationContext(request)).ToList();

            results.ShouldHaveSingleItem().MemberNames.ShouldBe(new[] { nameof(TerminalVerificationRequestDto.PdvCode) });
        }

        [Fact]
        public void Request_InTheBoxShape_DoesNotRequireAPdvCode_BecauseAHostHasNoMerchant()
        {
            var request = new TerminalVerificationRequestDto
            {
                TerminalCode = "DEV-SN-HOST",
                Imprint = "i",
                PublicKey = "k",
                HostedTerminals = new List<HostedTerminalReferenceDto>()
            };

            request.DeclaresHostedTerminals.ShouldBeTrue();
            request.Validate(new ValidationContext(request)).ShouldBeEmpty();
        }
    }
}
