// ---------------------------------------------------------------------------------------------
//  MULTI-MERCHANT S3.6 - "All back-office authenticated and actor-scoped."
//
//  The hosted-terminal endpoints shipped authenticated and permission-gated but NOT actor-scoped:
//  a permission says what a role may do, never whose rows it may do it to. A back-office user
//  assigned to operator A could therefore manage the merchants on a box belonging to operator B -
//  a horizontal access hole of the pentest's F-17 family.
//
//  These are NOT characterization tests. They describe behaviour that did not exist before this
//  story and are the acceptance criterion for it. They drive the REAL
//  RequireTerminalActorAccessAttribute over a synthetic action, the way
//  Payment's MultiMerchantScopeResolutionTests drive MerchantConfiguration's equivalent, so what is
//  under test is the filter as the MVC pipeline will actually run it - not a re-implementation of
//  its rules.
//
//  The load-bearing fact of the whole story is in HostChain_IsItsOwnActorAndItsOperator below: a
//  Host has a NULL PdvId, so its operator id is the ONLY thing in its chain that can tell operator
//  A's boxes from operator B's.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Services.Authorization;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Volo.Abp.Users;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class HostedEndpointActorScopeTests
    {
        private static readonly Guid OperatorA = Guid.Parse("0a000000-0000-4000-8000-00000000000a");
        private static readonly Guid OperatorB = Guid.Parse("0b000000-0000-4000-8000-00000000000b");
        private static readonly Guid MerchantOfA = Guid.Parse("0c000000-0000-4000-8000-00000000000c");
        private static readonly Guid MerchantOfB = Guid.Parse("0d000000-0000-4000-8000-00000000000d");

        private readonly TerminalCrudCharacterizationHarness _h = new();
        private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

        private readonly Terminal _boxOfA;
        private readonly Terminal _boxOfB;
        private readonly Terminal _standaloneOfA;
        private readonly Terminal _standaloneOfB;

        public HostedEndpointActorScopeTests()
        {
            _boxOfA = _h.GivenHost(externalTerminalId: "DEV-SN-A", serialNumber: "SN-A");
            _boxOfA.ParentActorId = OperatorA;

            _boxOfB = _h.GivenHost(externalTerminalId: "DEV-SN-B", serialNumber: "SN-B");
            _boxOfB.ParentActorId = OperatorB;

            _standaloneOfA = _h.GivenTerminal(externalTerminalId: "TRM-A", serialNumber: "SN-TRM-A", pdvId: MerchantOfA);
            _standaloneOfA.ParentActorId = OperatorA;

            _standaloneOfB = _h.GivenTerminal(externalTerminalId: "TRM-B", serialNumber: "SN-TRM-B", pdvId: MerchantOfB);
            _standaloneOfB.ParentActorId = OperatorB;

            GivenBackOfficeUser(assignedActorType: "operator", operators: new[] { OperatorA });
        }

        // ===================================================================== the hole itself (S3.6)

        /// <summary>
        /// THE acceptance criterion. Operator A's back office asks for the merchants on operator B's
        /// box and is refused - before the action runs, so the app service is never reached and the
        /// answer says nothing about whether that box exists.
        /// </summary>
        [Fact]
        public async Task AUserScopedToOperatorA_IsRefusedOnOperatorBsBox()
        {
            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId"),
                HttpMethods.Get,
                ("hostId", _boxOfB.Id));

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        /// <summary>
        /// The other half, and the one that makes the first half mean something: the same user, the
        /// same route, their OWN box - allowed through untouched.
        /// </summary>
        [Fact]
        public async Task AUserScopedToOperatorA_StillReachesTheirOwnBox()
        {
            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId"),
                HttpMethods.Get,
                ("hostId", _boxOfA.Id));

            outcome.Allowed.ShouldBeTrue();
            outcome.StatusCode.ShouldBeNull();
        }

        // ============================================================ both route ids, not just the box

        /// <summary>
        /// Attach names two terminals. Gating only the box would let operator A take operator B's
        /// terminal and attach it to A's own hardware - and attach is not a cosmetic link: it strips
        /// the row's serial, imprint, SoftPOS flag and ntfy topic on the way in.
        /// </summary>
        [Fact]
        public async Task Attach_IsRefused_WhenTheMERCHANTBelongsToAnotherOperator_EvenOnTheCallersOwnBox()
        {
            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId", "hostedId"),
                HttpMethods.Post,
                ("hostId", _boxOfA.Id),
                ("hostedId", _standaloneOfB.Id));

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task Attach_IsAllowed_WhenBothTheBoxAndTheMerchantAreTheCallersOwn()
        {
            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId", "hostedId"),
                HttpMethods.Post,
                ("hostId", _boxOfA.Id),
                ("hostedId", _standaloneOfA.Id));

            outcome.Allowed.ShouldBeTrue();
            outcome.StatusCode.ShouldBeNull();
        }

        /// <summary>Detach is the same two ids and therefore the same gate, on a different verb.</summary>
        [Fact]
        public async Task Detach_IsRefused_OnAnotherOperatorsBox()
        {
            var hostedOnB = _h.GivenHostedTerminal(_boxOfB, MerchantOfB, externalTerminalId: "TRM-ON-B");
            hostedOnB.ParentActorId = OperatorB;

            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId", "hostedId"),
                HttpMethods.Delete,
                ("hostId", _boxOfB.Id),
                ("hostedId", hostedOnB.Id));

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        // ============================================ the FOURTH hosting write: create (body-bound)

        /// <summary>
        /// CreateWithActorAsync writes the hosting relationship too — <c>ParentTerminalId</c> on the
        /// body stands a brand-new merchant on a box — and it is HTTP-exposed as a conventional
        /// controller action. Gating only the three route-based endpoints would have left the very
        /// same cross-operator write reachable through create.
        /// </summary>
        [Fact]
        public async Task CreateHosted_IsRefused_WhenTheBoxBelongsToAnotherOperator()
        {
            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("input.ParentTerminalId"),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto { ParentTerminalId = _boxOfB.Id, PdvId = MerchantOfA }));

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task CreateHosted_IsAllowed_OnTheCallersOwnBox()
        {
            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("input.ParentTerminalId"),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto { ParentTerminalId = _boxOfA.Id, PdvId = MerchantOfA }));

            outcome.Allowed.ShouldBeTrue();
            outcome.StatusCode.ShouldBeNull();
        }

        /// <summary>
        /// The gate must be invisible to the shape that is the entire fleet today. A Standalone or Host
        /// create carries a NULL ParentTerminalId — no target, so nothing to scope, and the request
        /// reaches the app service exactly as it did before this attribute existed.
        ///
        /// <para>
        /// CHANGED BY D4. This used to pass <c>MerchantOfB</c> — another operator's merchant — with the
        /// comment "out of scope, still allowed", which was the precise statement of the hole D4
        /// closes. The shape being asserted here is "no BOX is named", so the merchant is now the
        /// caller's own and a foreign one gets its own test below.
        /// </para>
        /// </summary>
        [Theory]
        [InlineData(true)]   // Standalone: a PDV, no parent
        [InlineData(false)]  // Host: no PDV, no parent
        public async Task ACreateThatNamesNoBox_IsUntouchedByTheTerminalHalfOfTheGate(bool withPdv)
        {
            _h.GivenPdv(MerchantOfA, OperatorA);

            var outcome = await RunAsync(
                ProductionCreateGate(),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto
                {
                    ParentTerminalId = null,
                    PdvId = withPdv ? MerchantOfA : (Guid?)null
                }));

            outcome.Allowed.ShouldBeTrue();
            outcome.StatusCode.ShouldBeNull();
        }

        // ============================================================ D4: the merchant, not just the box

        /// <summary>
        /// THE D4 acceptance criterion. S3.6 gated <c>ParentTerminalId</c> and deliberately left
        /// <c>PdvId</c> alone, recording it as pre-existing. The consequence was that a back-office
        /// user anchored to operator A, holding <c>Terminals.Create</c>, could still create a terminal
        /// FOR operator B's merchant — a row that bills to somebody else's PDV. Same horizontal-access
        /// family as the hosting routes, same create route, one field over.
        /// </summary>
        [Fact]
        public async Task CreateStandalone_IsRefused_WhenTheMERCHANTBelongsToAnotherOperator()
        {
            _h.GivenPdv(MerchantOfB, OperatorB);

            var outcome = await RunAsync(
                ProductionCreateGate(),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto { ParentTerminalId = null, PdvId = MerchantOfB }));

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);

            // The merchant's operator really was resolved from MerchantConfiguration - the edge that
            // decides this lives there, not in the Terminals table.
            _h.RequestedPdvIds.ShouldContain(MerchantOfB.ToString());
        }

        [Fact]
        public async Task CreateStandalone_IsAllowed_ForAMerchantOfTheCallersOwnOperator()
        {
            _h.GivenPdv(MerchantOfA, OperatorA);

            var outcome = await RunAsync(
                ProductionCreateGate(),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto { ParentTerminalId = null, PdvId = MerchantOfA }));

            outcome.Allowed.ShouldBeTrue();
            outcome.StatusCode.ShouldBeNull();
        }

        /// <summary>
        /// A PDV-assigned user creating for their OWN merchant is answered without leaving the
        /// process: their anchor IS the id in the request, so there is nothing to resolve.
        /// </summary>
        [Fact]
        public async Task APdvAssignedUser_CreatingForTheirOwnMerchant_IsAllowedWithoutAskingMerchantConfig()
        {
            GivenBackOfficeUser(assignedActorType: "pdv", operators: Array.Empty<Guid>(), pdvs: new[] { MerchantOfA });

            var outcome = await RunAsync(
                ProductionCreateGate(),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto { ParentTerminalId = null, PdvId = MerchantOfA }));

            outcome.Allowed.ShouldBeTrue();
            _h.RequestedPdvIds.ShouldBeEmpty();
        }

        /// <summary>
        /// The empty Guid is the long-standing "the back office sent no PDV" drift, not an id. It is
        /// "no target" here exactly as it is dropped from <see cref="TerminalActorChain"/>, so the
        /// pre-existing mis-filled-form path is not turned into a 403 by this change.
        /// </summary>
        [Fact]
        public async Task ACreateWithTheEmptyGuidAsItsMerchant_IsNotAnAccessDecision()
        {
            var outcome = await RunAsync(
                ProductionCreateGate(),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto { ParentTerminalId = null, PdvId = Guid.Empty }));

            outcome.Allowed.ShouldBeTrue();
            _h.RequestedPdvIds.ShouldBeEmpty();
        }

        /// <summary>
        /// A merchant MerchantConfiguration has never heard of is not somebody else's - it is nobody's.
        /// Same rule as an unknown terminal id: the filter steps aside and the endpoint answers.
        /// </summary>
        [Fact]
        public async Task ACreateNamingAMerchantThatDoesNotExist_IsLeftToTheEndpoint()
        {
            var outcome = await RunAsync(
                ProductionCreateGate(),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto { ParentTerminalId = null, PdvId = Guid.NewGuid() }));

            outcome.Allowed.ShouldBeTrue();
            outcome.StatusCode.ShouldBeNull();
        }

        /// <summary>
        /// An authorization gate that cannot decide must not allow. Refusing costs nothing in
        /// availability terms here: the create it guards calls MerchantConfiguration to mint the
        /// terminal's Actor a few lines later, so a request that cannot resolve a PDV could not have
        /// succeeded anyway.
        /// </summary>
        [Fact]
        public async Task ACreateWhoseMerchantCannotBeResolved_IsRefusedRatherThanWavedThrough()
        {
            _h.GivenPdv(MerchantOfA, OperatorA);
            _h.GivenPdvLookupIsUnavailable(MerchantOfA);

            var outcome = await RunAsync(
                ProductionCreateGate(),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto { ParentTerminalId = null, PdvId = MerchantOfA }));

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        /// <summary>A super-admin is unrestricted here too, and pays no gRPC hop for it.</summary>
        [Fact]
        public async Task ASuperAdmin_CreatesForAnyMerchant()
        {
            GivenBackOfficeUser(assignedActorType: null, operators: Array.Empty<Guid>(), roles: new[] { "AdminCMI" });
            _h.GivenPdv(MerchantOfB, OperatorB);

            var outcome = await RunAsync(
                ProductionCreateGate(),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto { ParentTerminalId = null, PdvId = MerchantOfB }));

            outcome.Allowed.ShouldBeTrue();
            _h.RequestedPdvIds.ShouldBeEmpty();
        }

        /// <summary>
        /// A create that names BOTH a foreign box and the caller's own merchant is refused on the box,
        /// without a gRPC hop: the cheap local check runs first.
        /// </summary>
        [Fact]
        public async Task WhenTheBoxIsAlreadyOutOfScope_TheMerchantIsNotEvenResolved()
        {
            _h.GivenPdv(MerchantOfA, OperatorA);

            var outcome = await RunAsync(
                ProductionCreateGate(),
                HttpMethods.Post,
                ("input", new CreateTerminalWithActorDto { ParentTerminalId = _boxOfB.Id, PdvId = MerchantOfA }));

            outcome.Allowed.ShouldBeFalse();
            _h.RequestedPdvIds.ShouldBeEmpty();
        }

        /// <summary>
        /// The gate is worthless if it is not on the create route. Asserted by reflection over the app
        /// service, because that class IS the conventional controller ABP exposes.
        /// </summary>
        [Fact]
        public void TheCreateEndpoint_CarriesTheActorScopeGate_OnItsBodysParentTerminalId()
        {
            var action = typeof(TerminalsAppService)
                .GetMethod(nameof(ITerminalsAppService.CreateWithActorAsync))
                .ShouldNotBeNull();

            var gate = action
                .GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true)
                .Cast<RequireTerminalActorAccessAttribute>()
                .SingleOrDefault()
                .ShouldNotBeNull("CreateWithActorAsync is not actor-scoped");

            gate.TerminalIdArguments.ShouldBe(new[] { "input.ParentTerminalId" });

            // D4: and the merchant, which S3.6 deliberately left ungated.
            gate.PdvIdArguments.ShouldBe(new[] { "input.PdvId" });

            // ...and the dotted paths really resolve against the action's signature, so renaming either
            // half cannot silently turn the gate into a no-op.
            var parameter = action.GetParameters().Single();
            parameter.Name.ShouldBe("input");
            parameter.ParameterType
                .GetProperty(nameof(CreateTerminalWithActorDto.ParentTerminalId))
                .ShouldNotBeNull();
            parameter.ParameterType
                .GetProperty(nameof(CreateTerminalWithActorDto.PdvId))
                .ShouldNotBeNull();
        }

        /// <summary>
        /// The gate exactly as production declares it on <c>CreateWithActorAsync</c>. Read off the
        /// attribute rather than re-typed, so a test cannot pass against a configuration the route
        /// does not actually have.
        /// </summary>
        private static RequireTerminalActorAccessAttribute ProductionCreateGate()
            => typeof(TerminalsAppService)
                .GetMethod(nameof(ITerminalsAppService.CreateWithActorAsync))!
                .GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true)
                .Cast<RequireTerminalActorAccessAttribute>()
                .Single();

        /// <summary>
        /// And create is still HTTP-only in the way that matters: the filter is MVC machinery, so an
        /// in-process call never runs it. Recorded because it is the premise the rule below rests on —
        /// grep confirms the only consumer is the back office over HTTP.
        /// </summary>
        [Fact]
        public async Task TheGate_DoesNothingWhenNoBodyIsBound_AsOnAnInProcessCall()
        {
            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("input.ParentTerminalId"),
                HttpMethods.Post,
                Array.Empty<(string, object?)>());

            outcome.Allowed.ShouldBeTrue();
        }

        // ================================================================== the other caller shapes

        [Fact]
        public async Task ASuperAdmin_ReachesEveryBox()
        {
            GivenBackOfficeUser(assignedActorType: null, operators: Array.Empty<Guid>(), roles: new[] { "AdminCMI" });

            (await RunAsync(new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Post, ("hostId", _boxOfB.Id)))
                .Allowed.ShouldBeTrue();
        }

        /// <summary>
        /// The CMI read-across role may look at any box, and may change none: read-across is not
        /// write-across, so the very same caller is refused the moment the verb stops being a GET.
        /// </summary>
        [Fact]
        public async Task TheReadAcrossRole_MayGetAnyBoxButMayNotWriteToOne()
        {
            GivenBackOfficeUser(assignedActorType: null, operators: Array.Empty<Guid>(), roles: new[] { "cmiuser" });

            (await RunAsync(new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Get, ("hostId", _boxOfB.Id)))
                .Allowed.ShouldBeTrue();

            var write = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId", "hostedId"),
                HttpMethods.Post,
                ("hostId", _boxOfB.Id),
                ("hostedId", _standaloneOfB.Id));

            write.Allowed.ShouldBeFalse();
            write.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        /// <summary>
        /// A back-office user with a permission but no assignment at all is refused rather than
        /// defaulted to the whole fleet. Deny-by-default is the point: an unassigned account is the
        /// state a half-provisioned user is in.
        /// </summary>
        [Fact]
        public async Task AUserWithNoAssignmentAtAll_IsRefused()
        {
            GivenBackOfficeUser(assignedActorType: "operator", operators: Array.Empty<Guid>());

            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Get, ("hostId", _boxOfA.Id));

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        /// <summary>
        /// A PDV-assigned user reaches the terminals of their own merchant through the PDV link, and
        /// no further: the chain is resolved per row, not from the caller's level alone.
        /// </summary>
        [Fact]
        public async Task APdvAssignedUser_ReachesTheirOwnMerchantsTerminalAndNoOther()
        {
            GivenBackOfficeUser(assignedActorType: "pdv", operators: Array.Empty<Guid>(), pdvs: new[] { MerchantOfA });

            (await RunAsync(new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Get, ("hostId", _standaloneOfA.Id)))
                .Allowed.ShouldBeTrue();

            (await RunAsync(new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Get, ("hostId", _standaloneOfB.Id)))
                .Allowed.ShouldBeFalse();
        }

        /// <summary>
        /// A PDV-assigned user does NOT acquire the box their merchant stands on. The box belongs to
        /// the operator; the merchant's anchor is one level down and scoping never walks upward.
        /// </summary>
        [Fact]
        public async Task APdvAssignedUser_DoesNotAcquireTheBoxTheirMerchantStandsOn()
        {
            _h.GivenHostedTerminal(_boxOfA, MerchantOfA, externalTerminalId: "TRM-ON-A");
            GivenBackOfficeUser(assignedActorType: "pdv", operators: Array.Empty<Guid>(), pdvs: new[] { MerchantOfA });

            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Get, ("hostId", _boxOfA.Id));

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        /// <summary>
        /// An id that names no row is not an access decision: the filter steps aside so the app
        /// service raises its own coded not-found, which is the same answer an in-scope caller gets
        /// for the same id. Turning it into a 403 would make "does not exist" and "not yours"
        /// distinguishable only to the caller who owns the box.
        /// </summary>
        [Fact]
        public async Task AnIdThatNamesNoTerminal_IsLeftToTheEndpointsOwnNotFound()
        {
            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Get, ("hostId", Guid.NewGuid()));

            outcome.Allowed.ShouldBeTrue();
            outcome.StatusCode.ShouldBeNull();
        }

        /// <summary>A soft-deleted box is invisible, so it is "not there", not "not yours".</summary>
        [Fact]
        public async Task ASoftDeletedBox_IsNotThereRatherThanForbidden()
        {
            var deleted = _h.GivenHost(externalTerminalId: "DEV-SN-GONE", serialNumber: "SN-GONE", isDeleted: true);
            deleted.ParentActorId = OperatorB;

            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Get, ("hostId", deleted.Id));

            outcome.Allowed.ShouldBeTrue();
        }

        /// <summary>
        /// CONSEQUENCE, recorded here because it will otherwise be discovered in production. A Host
        /// created WITHOUT a <c>ParentActorId</c> - which is what a create that omits it does, and
        /// what tests/postman's own host create does today - has no operator in its chain, so nothing
        /// but its own terminal actor can be anchored to it. An operator-scoped user is therefore
        /// refused on it and only a super-admin can manage it.
        ///
        /// <para>
        /// This is a property of the platform's scoping model, not of this gate: the same column is
        /// what MerchantConfiguration's <c>RequireActorAccess</c> resolves for
        /// <c>terminals/{hostId}/configuration</c>, so such a box is already unreachable there. The
        /// fix belongs at provisioning - a box is owned by an operator and should be created saying
        /// so - and is deliberately NOT made here: refusing a create is an S3.1 change, and silently
        /// widening the gate to admit an operator-less box would defeat its whole purpose.
        /// </para>
        /// </summary>
        [Fact]
        public async Task ABoxProvisionedWithNoOperator_IsManageableOnlyByASuperAdmin()
        {
            var orphanBox = _h.GivenHost(externalTerminalId: "DEV-SN-NOOP", serialNumber: "SN-NOOP");
            orphanBox.ParentActorId = Guid.Empty;

            TerminalActorChain.Of(orphanBox).ShouldBe(new[] { orphanBox.ActorId });

            (await RunAsync(new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Get, ("hostId", orphanBox.Id)))
                .Allowed.ShouldBeFalse();

            GivenBackOfficeUser(assignedActorType: null, operators: Array.Empty<Guid>(), roles: new[] { "admin" });

            (await RunAsync(new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Get, ("hostId", orphanBox.Id)))
                .Allowed.ShouldBeTrue();
        }

        // ============================================================== the chain the gate resolves

        /// <summary>
        /// Why the operator id carries this whole story: a Host has NO merchant, so {own actor,
        /// operator} is everything its chain contains. Take the operator out and nothing distinguishes
        /// operator A's boxes from operator B's.
        /// </summary>
        [Fact]
        public void HostChain_IsItsOwnActorAndItsOperator_BecauseAHostHasNoMerchant()
        {
            _boxOfA.PdvId.ShouldBeNull();
            _boxOfA.Role.ShouldBe(TerminalRole.Host);

            var chain = TerminalActorChain.Of(_boxOfA);

            chain.ShouldBe(new[] { _boxOfA.ActorId, OperatorA }, ignoreOrder: true);
        }

        /// <summary>A merchant's row is reachable from all three levels; a hosted row is no exception.</summary>
        [Fact]
        public void HostedChain_IsItsOwnActorItsMerchantAndItsOperator()
        {
            var hosted = _h.GivenHostedTerminal(_boxOfA, MerchantOfA, externalTerminalId: "TRM-CHAIN");
            hosted.ParentActorId = OperatorA;

            TerminalActorChain.Of(hosted)
                .ShouldBe(new[] { hosted.ActorId, MerchantOfA, OperatorA }, ignoreOrder: true);
        }

        /// <summary>
        /// Guid.Empty is dropped from the chain. It is the pre-existing "the back office sent no
        /// value" drift on both PdvId and ParentActorId, and leaving it in would let a malformed
        /// anchor claim match a terminal on two absent values being equal.
        /// </summary>
        [Fact]
        public void TheEmptyGuid_IsNotPartOfAnyChain()
        {
            var drifted = _h.GivenTerminal(externalTerminalId: "TRM-DRIFT", serialNumber: "SN-DRIFT", pdvId: Guid.Empty);
            drifted.ParentActorId = Guid.Empty;

            var chain = TerminalActorChain.Of(drifted);

            chain.ShouldBe(new[] { drifted.ActorId });
            chain.ShouldNotContain(Guid.Empty);
        }

        [Fact]
        public async Task AnEmptyAnchorClaim_DoesNotMatchADriftedTerminal()
        {
            var drifted = _h.GivenTerminal(externalTerminalId: "TRM-DRIFT2", serialNumber: "SN-DRIFT2", pdvId: Guid.Empty);
            drifted.ParentActorId = Guid.Empty;

            GivenBackOfficeUser(assignedActorType: "operator", operators: new[] { Guid.Empty });

            var outcome = await RunAsync(
                new RequireTerminalActorAccessAttribute("hostId"), HttpMethods.Get, ("hostId", drifted.Id));

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        // ================================================================== the endpoints are wired

        /// <summary>
        /// The gate is worthless if it is not on the routes. Every action on
        /// TerminalHostingController must carry it, and the two write actions must name the merchant
        /// as well as the box.
        /// </summary>
        [Theory]
        [InlineData(nameof(CMIBills.POSAuthentication.Controllers.TerminalHostingController.GetHostedAsync), new[] { "hostId" })]
        [InlineData(nameof(CMIBills.POSAuthentication.Controllers.TerminalHostingController.AttachHostedAsync), new[] { "hostId", "hostedId" })]
        [InlineData(nameof(CMIBills.POSAuthentication.Controllers.TerminalHostingController.DetachHostedAsync), new[] { "hostId", "hostedId" })]
        public void EveryHostedEndpoint_CarriesTheActorScopeGate(string actionName, string[] expectedArguments)
        {
            var action = typeof(CMIBills.POSAuthentication.Controllers.TerminalHostingController)
                .GetMethod(actionName)
                .ShouldNotBeNull();

            var gate = action
                .GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true)
                .Cast<RequireTerminalActorAccessAttribute>()
                .SingleOrDefault()
                .ShouldNotBeNull($"{actionName} is not actor-scoped");

            gate.TerminalIdArguments.ShouldBe(expectedArguments);

            // ...and each named argument really is a parameter of the action, so a rename cannot
            // silently turn the gate into a no-op.
            var parameters = action.GetParameters().Select(p => p.Name).ToList();
            foreach (var argument in expectedArguments)
            {
                parameters.ShouldContain(argument);
            }
        }

        /// <summary>
        /// RULE: the scope gate must NOT reach in-process callers. It is an HTTP action filter and the
        /// app-service methods behind these routes carry none of it - anything calling them from a
        /// terminal, gRPC or event path has no back-office principal and would be denied.
        /// </summary>
        [Theory]
        [InlineData(nameof(ITerminalsAppService.GetHostedTerminalsAsync))]
        [InlineData(nameof(ITerminalsAppService.AttachHostedTerminalAsync))]
        [InlineData(nameof(ITerminalsAppService.DetachHostedTerminalAsync))]
        public void TheAppServiceMethods_CarryNoScopeGate(string methodName)
        {
            typeof(TerminalsAppService)
                .GetMethod(methodName)
                .ShouldNotBeNull()
                .GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true)
                .ShouldBeEmpty();
        }

        // ------------------------------------------------------------------------------ plumbing

        private sealed record FilterOutcome(bool Allowed, int? StatusCode);

        private void GivenBackOfficeUser(
            string? assignedActorType,
            IReadOnlyCollection<Guid> operators,
            IReadOnlyCollection<Guid>? pdvs = null,
            string[]? roles = null)
        {
            _currentUser.Roles.Returns(roles ?? Array.Empty<string>());
            _currentUser.IsAuthenticated.Returns(true);

            SetClaim(CallerActorClaims.AssignedActorTypeClaim, assignedActorType);
            SetClaim(CallerActorClaims.OperatorsClaim, Csv(operators));
            SetClaim(CallerActorClaims.PdvsClaim, Csv(pdvs ?? Array.Empty<Guid>()));
            SetClaim(CallerActorClaims.TerminalsClaim, null);
        }

        private void SetClaim(string claimType, string? value)
            => _currentUser.FindClaim(claimType)
                .Returns(string.IsNullOrEmpty(value) ? (Claim?)null : new Claim(claimType, value));

        private static string Csv(IReadOnlyCollection<Guid> ids)
            => string.Join(",", ids.Select(id => id.ToString()));

        private IServiceProvider BuildServices()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(_currentUser);
            services.AddSingleton(_h.Repository);

            // D4: the merchant half of the gate resolves the PDV's operator through
            // MerchantConfiguration, so the filter needs the same facade the app service uses.
            services.AddSingleton(_h.MerchantConfigService);

            return services.BuildServiceProvider();
        }

        /// <summary>
        /// Runs the REAL filter over a synthetic action carrying the given bound arguments, and reports
        /// whether the pipeline continued and what the short-circuit result was.
        /// </summary>
        // ================================================== D1. Every HTTP door onto the public key
        //
        // The re-key controller D1 added is permission-gated and actor-scoped, and its own comment
        // claimed that made it "the authorised way to change a terminal's public key". It was not.
        // TerminalUpdateDto and UpdateTerminalWithActorDto both carry PublicKey, and both reach a
        // manager that writes it - so the ordinary back-office PUTs were a second and third door onto
        // exactly the impersonation the re-key route exists to control, open to any holder of
        // Terminals.Edit regardless of which operator they are assigned to.
        //
        // These tests pin the property the register actually needs: not "one endpoint is safe", but
        // "no HTTP route can write a public key outside the caller's scope".

        /// <summary>
        /// The generic PUT carries the scope gate on its route id.
        /// </summary>
        [Fact]
        public void TheGenericUpdateRoute_IsActorScoped_BecauseItsBodyCarriesAPublicKey()
        {
            var action = typeof(TerminalsAppService)
                .GetMethod(nameof(ITerminalsAppService.UpdateAsync), new[] { typeof(Guid), typeof(TerminalUpdateDto) })
                .ShouldNotBeNull();

            var gate = action
                .GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true)
                .Cast<RequireTerminalActorAccessAttribute>()
                .SingleOrDefault()
                .ShouldNotBeNull("UpdateAsync writes PublicKey but is not actor-scoped");

            gate.TerminalIdArguments.ShouldBe(new[] { "id" });

            // The gated argument really is this action's terminal id, so renaming it cannot silently
            // turn the gate into a no-op.
            action.GetParameters().First().Name.ShouldBe("id");

            // And the premise: this DTO is a public-key write.
            typeof(TerminalUpdateDto).GetProperty("PublicKey").ShouldNotBeNull();
        }

        /// <summary>
        /// The with-actor PUT carries it too.
        /// </summary>
        [Fact]
        public void TheWithActorUpdateRoute_IsActorScoped_BecauseItsBodyCarriesAPublicKey()
        {
            var action = typeof(TerminalsAppService)
                .GetMethod(nameof(ITerminalsAppService.UpdateWithActorAsync))
                .ShouldNotBeNull();

            var gate = action
                .GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true)
                .Cast<RequireTerminalActorAccessAttribute>()
                .SingleOrDefault()
                .ShouldNotBeNull("UpdateWithActorAsync writes PublicKey but is not actor-scoped");

            gate.TerminalIdArguments.ShouldBe(new[] { "terminalId" });

            action.GetParameters().First().Name.ShouldBe("terminalId");

            typeof(UpdateTerminalWithActorDto).GetProperty("PublicKey").ShouldNotBeNull();
        }

        /// <summary>
        /// And the gates as production declares them actually refuse the cross-operator re-key, rather
        /// than merely being present. Operator A's back office tries to write a key onto operator B's
        /// terminal through each PUT in turn.
        /// </summary>
        [Fact]
        public async Task NeitherUpdateRoute_LetsOneOperatorRekeyAnothersTerminal()
        {
            var genericGate = typeof(TerminalsAppService)
                .GetMethod(nameof(ITerminalsAppService.UpdateAsync), new[] { typeof(Guid), typeof(TerminalUpdateDto) })!
                .GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true)
                .Cast<RequireTerminalActorAccessAttribute>()
                .Single();

            var withActorGate = typeof(TerminalsAppService)
                .GetMethod(nameof(ITerminalsAppService.UpdateWithActorAsync))!
                .GetCustomAttributes(typeof(RequireTerminalActorAccessAttribute), inherit: true)
                .Cast<RequireTerminalActorAccessAttribute>()
                .Single();

            var refusedGeneric = await RunAsync(genericGate, HttpMethods.Put, ("id", _standaloneOfB.Id));
            refusedGeneric.Allowed.ShouldBeFalse();
            refusedGeneric.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);

            var refusedWithActor = await RunAsync(withActorGate, HttpMethods.Put, ("terminalId", _standaloneOfB.Id));
            refusedWithActor.Allowed.ShouldBeFalse();
            refusedWithActor.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);

            // ...and the caller's own terminal is still editable, so this is a scope check and not a
            // blanket refusal.
            (await RunAsync(genericGate, HttpMethods.Put, ("id", _standaloneOfA.Id))).Allowed.ShouldBeTrue();
            (await RunAsync(withActorGate, HttpMethods.Put, ("terminalId", _standaloneOfA.Id))).Allowed.ShouldBeTrue();
        }

        private Task<FilterOutcome> RunAsync(
            RequireTerminalActorAccessAttribute gate,
            string httpMethod,
            params (string Name, Guid Value)[] arguments)
            => RunAsync(gate, httpMethod, arguments.Select(a => (a.Name, (object?)a.Value)).ToArray());

        /// <summary>
        /// Same, for an action whose target arrives inside a bound BODY rather than as a route id.
        /// </summary>
        private async Task<FilterOutcome> RunAsync(
            RequireTerminalActorAccessAttribute gate,
            string httpMethod,
            params (string Name, object? Value)[] arguments)
        {
            var httpContext = new DefaultHttpContext { RequestServices = BuildServices() };
            httpContext.Request.Method = httpMethod;

            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());

            var executing = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                arguments.ToDictionary(a => a.Name, a => (object?)a.Value),
                controller: new object());

            var continued = false;

            await gate.OnActionExecutionAsync(executing, () =>
            {
                continued = true;
                return Task.FromResult(new ActionExecutedContext(
                    actionContext, new List<IFilterMetadata>(), controller: new object()));
            });

            return new FilterOutcome(continued, (executing.Result as ObjectResult)?.StatusCode);
        }
    }
}
