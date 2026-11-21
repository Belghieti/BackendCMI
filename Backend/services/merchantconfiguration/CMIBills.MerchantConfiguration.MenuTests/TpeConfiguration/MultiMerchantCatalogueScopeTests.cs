// ---------------------------------------------------------------------------------------------------
// EPIC 8 / S8.3 — the bill catalogue on a multi-merchant box.
//
// BillGroupId lives on the terminal ROW, so it is per-row and therefore PER MERCHANT. Every catalogue
// read in this service resolves it the same way, through BillsAppService.GetBillsByActorCoreAsync:
//
//     extractive billers   BillersAppService.GetFatouratiBillersAsync  -> GetBillsByActorCoreAsync
//     extractive bills     BillsAppService.GetFatouratiBillsAsync      -> GetBillsByActorCoreAsync
//     declarative          BillersAppService.GetBillersWithBillsByActorAsync -> GetBillsByActorCoreAsync
//
// (extractive FORMS is the exception and needs nothing: GetFatouratiFormsAsync maps the request and
//  calls Fatourati — it never resolves a terminal or a bill group at all.)
//
// A HOST has no PDV (ADR-004) and therefore no bill group anywhere on the walk. Before this story the
// method fell through every branch and returned an empty page with a 200 — an answer indistinguishable
// from "this merchant has no bills", which sends whoever is debugging it hunting for a bill-group
// assignment that is correctly absent. S8.3 makes it an explicit, coded refusal.
//
// The second half of the story is reachability: a box authenticates and names one of ITS merchants in
// the route, and TerminalCallerRule.WithinChain refuses exactly that shape (a host's ancestry chain
// does not contain the rows hosted on it). WithinChainOrHosted is the opt-in widening, and the tests
// below pin that SelfOnly and WithinChain did NOT move with it.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Authentication;
using CMIBills.MerchantConfiguration.Billers;
using Microsoft.Extensions.Configuration;
using CMIBills.MerchantConfiguration.BillGroups;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.Controllers;
using CMIBills.MerchantConfiguration.Entities.Terminals;
using CMIBills.MerchantConfiguration.Grpc.InBound.Services;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.MerchantConfiguration.Services.Dtos.Billers;
using CMIBills.MerchantConfiguration.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.FileParses;
using CMIBills.MerchantConfiguration.Services.Fatourati;
using CMIBills.POSAuthentication;
using Grpc.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.ObjectMapping;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;
using Xunit;
using System.Security.Claims;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class MultiMerchantCatalogueScopeTests
    {
        private static readonly Guid HostA = Guid.Parse("c8000000-0000-4000-8000-0000000000a0");
        private static readonly Guid HostedA1 = Guid.Parse("c8000000-0000-4000-8000-0000000000a1");
        private static readonly Guid HostedB1 = Guid.Parse("c8000000-0000-4000-8000-0000000000b1");
        private static readonly Guid Standalone = Guid.Parse("c8000000-0000-4000-8000-0000000000c0");
        private static readonly Guid PdvActorId = Guid.Parse("c8000000-0000-4000-8000-0000000000d0");
        private static readonly Guid OperatorActorId = Guid.Parse("c8000000-0000-4000-8000-0000000000e0");

        // =============================================================================================
        // The derived role, on its own. Everything below depends on this reading blank the way proto3
        // means it: an absent id, not an id.
        // =============================================================================================

        [Theory]
        [InlineData("", "", true)]                                              // no PDV, no parent  -> HOST
        [InlineData(null, null, true)]
        [InlineData("   ", "", true)]
        [InlineData("00000000-0000-0000-0000-000000000000", "", true)]          // an unset id round-tripped
        public void IsHost_RecognisesABox(string pdvId, string parentTerminalId, bool expected)
        {
            TerminalRoleRules.IsHost(pdvId, parentTerminalId).ShouldBe(expected);
        }

        [Fact]
        public void IsHost_IsFalseForAStandaloneTerminal()
        {
            // PdvId set, no parent — the entire fleet today.
            TerminalRoleRules.IsHost(PdvActorId.ToString(), string.Empty).ShouldBeFalse();
        }

        [Fact]
        public void IsHost_IsFalseForAHostedTerminal()
        {
            TerminalRoleRules.IsHost(PdvActorId.ToString(), HostA.ToString()).ShouldBeFalse();
        }

        [Fact]
        public void IsHost_IsFalseForARowWithAParent_EvenIfItsPdvIsBlank()
        {
            // A parent link is positive evidence that the row is a merchant on a box. A blank PDV next to
            // it is a broken merchant row, not a box, and must not be silently reclassified as one.
            TerminalRoleRules.IsHost(string.Empty, HostA.ToString()).ShouldBeFalse();
        }

        // =============================================================================================
        // The catalogue resolution itself.
        // =============================================================================================

        [Fact]
        public async Task CatalogueForAHost_IsRefusedWithItsOwnCode_NotAnsweredWithAnEmptyPage()
        {
            var harness = new CatalogueHarness();
            harness.GivenHostTerminal(HostA);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => harness.Service.GetBillsByActorCoreAsync(HostA, "TERMINAL", new PagedAndSortedResultRequestDto()));

            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.TerminalIsHost);
            ex.Data["TerminalId"].ShouldBe(HostA);

            // Refused before the bill group is consulted at any level — the box has none to consult.
            await harness.BillGroups.DidNotReceiveWithAnyArgs()
                .GetBillsByGroupCodeCoreAsync(default!, default!);
        }

        [Fact]
        public async Task CatalogueForAHostedTerminal_ResolvesTHATMerchantsBillGroup()
        {
            // The merchant's own row carries the group, so the walk stops at the first step and never
            // reaches the PDV or the operator. Per-row means per-merchant: two merchants on one box get
            // two different catalogues.
            var harness = new CatalogueHarness();
            harness.GivenHostedTerminal(HostedA1, HostA, billGroupId: "GRP-A1");
            harness.GivenBillGroup("GRP-A1", "BILL-A1");

            var result = await harness.Service.GetBillsByActorCoreAsync(
                HostedA1, "TERMINAL", new PagedAndSortedResultRequestDto());

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Reference.ShouldBe("BILL-A1");
            await harness.BillGroups.Received(1).GetBillsByGroupCodeCoreAsync("GRP-A1", Arg.Any<PagedAndSortedResultRequestDto>());
        }

        // =============================================================================================
        // The 2026-09-11 regression, pinned.
        //
        // [Security] Phase 2 (bf062d1) put [Authorize(BillGroups.Default)] on
        // BillGroupsAppService.GetBillsByGroupCodeAsync to close a genuine anonymous read. ABP's
        // authorization interceptor also runs on in-process calls, and this walk reaches that method
        // through the injected IBillGroupsAppService — so for a terminal-only session (no user, therefore
        // no MerchantConfiguration.BillGroups permission) every rung threw AbpAuthorizationException, the
        // walk's catch swallowed it, and all three TPE catalogue reads answered 200 with an empty page.
        // Proven live on 2026-09-15 for terminal 18000023, whose BG00001 holds three bills.
        //
        // The permission stayed where it was; the walk moved to the un-gated core. These two tests are
        // what keeps it there — the first states the rule, the second is the exact shape that broke.
        // =============================================================================================

        [Fact]
        public async Task TheWalkNeverCallsTheGatedBillGroupRead()
        {
            var harness = new CatalogueHarness();
            harness.GivenStandaloneTerminal(Standalone, billGroupId: "GRP-SOLO");
            harness.GivenBillGroup("GRP-SOLO", "BILL-SOLO");

            await harness.Service.GetBillsByActorCoreAsync(
                Standalone, "TERMINAL", new PagedAndSortedResultRequestDto());

            // The [Authorize] one is the HTTP surface. An in-process caller that reaches for it is asking
            // ABP to demand a USER permission of a terminal that has no user.
            await harness.BillGroups.DidNotReceiveWithAnyArgs()
                .GetBillsByGroupCodeAsync(default!, default!);
        }

        [Fact]
        public async Task AnAuthorizationFailureInsideTheWalk_SurfacesInsteadOfBecomingAnEmptyPage()
        {
            // Precisely bf062d1's shape: the bill-group read refuses because the caller holds no user
            // permission. Before this fix the catch swallowed it and the terminal got 200 + []. The point
            // is not that this can still happen — it cannot, the walk no longer calls a gated method — it
            // is that if any rung ever refuses again, it says so instead of looking like an empty
            // catalogue.
            var harness = new CatalogueHarness();
            harness.GivenStandaloneTerminal(Standalone, billGroupId: "GRP-SOLO");
            harness.BillGroups
                .GetBillsByGroupCodeCoreAsync("GRP-SOLO", Arg.Any<PagedAndSortedResultRequestDto>())
                .Throws(new AbpAuthorizationException("no permission"));

            await Should.ThrowAsync<AbpAuthorizationException>(
                () => harness.Service.GetBillsByActorCoreAsync(
                    Standalone, "TERMINAL", new PagedAndSortedResultRequestDto()));
        }

        [Fact]
        public async Task AMissingRung_StillFallsThroughToTheNextOne()
        {
            // The other half of the rule: an ordinary failure on one rung is not fatal. It also pins the
            // split of the single shared try into one per rung — a PDV bill group that blows up used to
            // cancel the operator rung as well, because both lived in the same block.
            var harness = new CatalogueHarness();
            harness.GivenStandaloneTerminal(Standalone, billGroupId: "GRP-SOLO");
            harness.GivenPdv(PdvActorId, OperatorActorId, billGroupId: "GRP-PDV");
            harness.GivenBillGroup("GRP-PDV", "BILL-PDV");
            harness.BillGroups
                .GetBillsByGroupCodeCoreAsync("GRP-SOLO", Arg.Any<PagedAndSortedResultRequestDto>())
                .Throws(new InvalidOperationException("boom"));

            var result = await harness.Service.GetBillsByActorCoreAsync(
                Standalone, "TERMINAL", new PagedAndSortedResultRequestDto());

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Reference.ShouldBe("BILL-PDV");
        }

        [Fact]
        public async Task CatalogueForAStandaloneTerminal_IsUnchanged()
        {
            // The regression that matters: the host check must be invisible to the fleet that exists.
            var harness = new CatalogueHarness();
            harness.GivenStandaloneTerminal(Standalone, billGroupId: "GRP-SOLO");
            harness.GivenBillGroup("GRP-SOLO", "BILL-SOLO");

            var result = await harness.Service.GetBillsByActorCoreAsync(
                Standalone, "TERMINAL", new PagedAndSortedResultRequestDto());

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Reference.ShouldBe("BILL-SOLO");
        }

        [Fact]
        public async Task AHostedTerminalWithNoGroupOfItsOwn_StillFallsBackToItsPdv()
        {
            // The nearest-wins fallback is untouched by the host guard: a merchant that carries no group
            // of its own still inherits its PDV's, exactly as a standalone terminal does.
            var harness = new CatalogueHarness();
            harness.GivenHostedTerminal(HostedA1, HostA, billGroupId: string.Empty);
            harness.GivenPdv(PdvActorId, OperatorActorId, billGroupId: "GRP-PDV");
            harness.GivenBillGroup("GRP-PDV", "BILL-PDV");

            var result = await harness.Service.GetBillsByActorCoreAsync(
                HostedA1, "TERMINAL", new PagedAndSortedResultRequestDto());

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Reference.ShouldBe("BILL-PDV");
        }

        // =============================================================================================
        // The EXTRACTIVE route, where the refusal used to be conditional on the aggregator's answer.
        //
        // GetFatouratiBillsAsync used to call Fatourati FIRST and resolve the terminal three early
        // returns later. So a HOST whose upstream query came back empty fell out at
        // `!ListeCreances.Any()` with a 200 and `[]` — exactly the answer S8.3 exists to eliminate, and
        // only sometimes, which is worse than never. The role is now decided from the request alone,
        // before any SOAP is spent on a box.
        // =============================================================================================

        [Fact]
        public async Task ExtractiveCatalogueForAHost_IsRefused_EVENWhenFatouratiAnswersWithNothing()
        {
            var harness = new CatalogueHarness();
            harness.GivenHostTerminal(HostA);
            // Aggregator deliberately unconfigured: it returns null, i.e. the empty upstream answer that
            // used to swallow the refusal.

            var ex = await Should.ThrowAsync<BusinessException>(
                () => harness.Service.GetFatouratiBillsAsync(ExtractiveRequest()));

            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.TerminalIsHost);
            ex.Data["TerminalId"].ShouldBe(HostA.ToString());
            ex.Data["EntityType"].ShouldBe("Terminal");
        }

        [Fact]
        public async Task ExtractiveCatalogueForAHost_IsRefusedWithoutCallingTheAggregatorAtAll()
        {
            // No outbound SOAP is spent on client-supplied codes for a box: the role is a property of
            // the caller's own row and owes the aggregator nothing.
            var harness = new CatalogueHarness();
            harness.GivenHostTerminal(HostA);

            await Should.ThrowAsync<BusinessException>(
                () => harness.Service.GetFatouratiBillsAsync(ExtractiveRequest()));

            await harness.Aggregator.DidNotReceiveWithAnyArgs().ExecuteAsync(default!);
        }

        [Fact]
        public async Task ExtractiveCatalogueForAStandaloneTerminal_StillCallsTheAggregator_AndStillReturnsAnEmptyList()
        {
            // The other half: for the fleet that exists, an empty upstream answer is still an empty
            // list and the aggregator is still asked. The hoist must not have turned into a refusal
            // for anybody but a box.
            var harness = new CatalogueHarness();
            harness.GivenStandaloneTerminal(Standalone, billGroupId: "GRP-SOLO");

            var result = await harness.Service.GetFatouratiBillsAsync(ExtractiveRequest());

            result.ShouldBeEmpty();
            await harness.Aggregator.ReceivedWithAnyArgs(1).ExecuteAsync(default!);
        }

        [Fact]
        public async Task ExtractiveBILLERSForAHost_IsRefusedToo_AndTheAggregatorIsNeverAsked()
        {
            // The billers route has the same shape and had the same hole. Both are pinned so a later
            // edit cannot fix one and leave the other returning [].
            var harness = new CatalogueHarness();
            harness.GivenHostTerminal(HostA);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => harness.Billers.GetFatouratiBillersAsync(ExtractiveBillersRequest()));

            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.TerminalIsHost);
            ex.Data["TerminalId"].ShouldBe(HostA.ToString());

            await harness.BillersAggregator.DidNotReceiveWithAnyArgs().ExecuteAsync(default!);
        }

        [Fact]
        public async Task ExtractiveBILLERSForAStandaloneTerminal_StillCallsTheAggregator()
        {
            var harness = new CatalogueHarness();
            harness.GivenStandaloneTerminal(Standalone, billGroupId: "GRP-SOLO");

            var result = await harness.Billers.GetFatouratiBillersAsync(ExtractiveBillersRequest());

            result.ShouldBeEmpty();
            await harness.BillersAggregator.ReceivedWithAnyArgs(1).ExecuteAsync(default!);
        }

        private static GetBillersWithPaginationRequest ExtractiveBillersRequest() => new()
        {
            PaymentMode = "1", // the TPE sends the INTERNAL payment-method code (card); "EXTRACTIVE" is a payment MODE (ADR-002)
            OperatorCode = "OP-1",
            TerminalCode = CatalogueHarness.TerminalCode,
            PdvCode = "PDV-1"
        };

        private static GetBillsWithPaginationRequest ExtractiveRequest() => new()
        {
            PaymentMode = "1", // the TPE sends the INTERNAL payment-method code (card); "EXTRACTIVE" is a payment MODE (ADR-002)
            OperatorCode = "OP-1",
            TerminalCode = CatalogueHarness.TerminalCode,
            BillerCode = "0001",
            PdvCode = "PDV-1"
        };

        // =============================================================================================
        // Reachability — TerminalCallerRule.
        // =============================================================================================

        [Fact]
        public async Task WithinChainOrHosted_LetsABoxReachTheCatalogueOfAMerchantStandingOnIt()
        {
            var outcome = await RunFilterAsync(TerminalCallerRule.WithinChainOrHosted, callerTerminalId: HostA, targetActorId: HostedA1);

            outcome.Allowed.ShouldBeTrue();
        }

        [Fact]
        public async Task WithinChainOrHosted_StillRefusesAnotherBoxsMerchant()
        {
            var outcome = await RunFilterAsync(TerminalCallerRule.WithinChainOrHosted, callerTerminalId: HostA, targetActorId: HostedB1);

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task WithinChain_IsUnchanged_AndStillDoesNotReachAHostedTerminal()
        {
            // If this ever goes green the two rules have been merged, and every WithinChain endpoint in
            // the service — most of them — has silently widened by one hop.
            var outcome = await RunFilterAsync(TerminalCallerRule.WithinChain, callerTerminalId: HostA, targetActorId: HostedA1);

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task SelfOnly_IsUnchanged_AndStillDoesNotReachAHostedTerminal()
        {
            var outcome = await RunFilterAsync(TerminalCallerRule.SelfOnly, callerTerminalId: HostA, targetActorId: HostedA1);

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task EveryRule_StillLetsATerminalActOnItself_AndWithinChainOrHostedStillReachesItsAncestors()
        {
            foreach (var rule in new[]
                     {
                         TerminalCallerRule.SelfOnly,
                         TerminalCallerRule.WithinChain,
                         TerminalCallerRule.WithinChainOrHosted
                     })
            {
                (await RunFilterAsync(rule, Standalone, Standalone)).Allowed
                    .ShouldBeTrue($"rule {rule} refused a terminal acting on itself");
            }

            // The new value is WithinChain PLUS one step down, not INSTEAD of it.
            (await RunFilterAsync(TerminalCallerRule.WithinChainOrHosted, Standalone, PdvActorId)).Allowed.ShouldBeTrue();
            (await RunFilterAsync(TerminalCallerRule.WithinChainOrHosted, Standalone, OperatorActorId)).Allowed.ShouldBeTrue();
        }

        [Fact]
        public void OnlyTheDeclarativeCatalogueEndpointOptedIntoTheWiderRule()
        {
            // A widening is only safe if it is narrow. This asserts WHERE the new value is used, so that
            // adding it to another endpoint is a decision someone has to make on purpose.
            var declarative = typeof(DeclarativeBillFlowController)
                .GetMethod(nameof(DeclarativeBillFlowController.GetBillersWithBillsByActorAsync))
                .ShouldNotBeNull()
                .GetCustomAttribute<RequireActorAccessAttribute>()
                .ShouldNotBeNull();

            declarative.TerminalRule.ShouldBe(TerminalCallerRule.WithinChainOrHosted);
            declarative.ActorIdArgument.ShouldBe("entityId");

            // The bills-by-actor app-service endpoints are NOT part of the TPE catalogue flow and keep
            // the narrower rule.
            typeof(BillsAppService)
                .GetMethod(nameof(BillsAppService.GetBillsByActorAsync))
                .ShouldNotBeNull()
                .GetCustomAttribute<RequireActorAccessAttribute>()
                .ShouldNotBeNull()
                .TerminalRule.ShouldBe(TerminalCallerRule.WithinChain);
        }

        // =============================================================================================
        // The declarative FORM read — /declarative/forms/bills/{billId}.
        //
        // bf062d1 also gated this one (F-17 sweep row 10, a real hole: any terminal could read any bill's
        // form by id). It used EntityKind.Bill with the default SelfOnly, and EntityKind.Bill resolves to
        // the BILLER's actor — so the gate asked whether a terminal's actor id equals a biller's. It never
        // does: a biller hangs off an operator through the OPERATOR_BILLER relation, not the hierarchy.
        // Every terminal got 403 for every bill, including the ones its own catalogue had just returned.
        // Proven live 2026-09-15: terminal 18000023 refused the form for bill 05, which it had just been
        // handed.
        //
        // WithinCatalogue asks the question a form read actually has: is this bill in MY catalogue.
        // =============================================================================================

        private static readonly Guid BillInCatalogue = Guid.Parse("c8000000-0000-4000-8000-0000000000f1");
        private static readonly Guid BillNotInCatalogue = Guid.Parse("c8000000-0000-4000-8000-0000000000f2");
        private static readonly Guid BillerActorId = Guid.Parse("c8000000-0000-4000-8000-0000000000fa");

        [Fact]
        public async Task AFormForABillInTheTerminalsOwnCatalogue_IsAllowed()
        {
            var outcome = await RunBillFilterAsync(
                TerminalCallerRule.WithinCatalogue, Standalone, BillInCatalogue);

            outcome.Allowed.ShouldBeTrue("a terminal must be able to read the form of a bill it was just offered");
        }

        [Fact]
        public async Task AFormForABillOutsideTheCatalogue_IsStillRefused()
        {
            // F-17 row 10 stays closed. The fix widens the gate to the catalogue, not to every bill.
            var outcome = await RunBillFilterAsync(
                TerminalCallerRule.WithinCatalogue, Standalone, BillNotInCatalogue);

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(403);
        }

        [Fact]
        public async Task SelfOnlyOnABillTarget_RefusesEvenAnEntitledBill_WhichIsWhyItCannotBeUsedHere()
        {
            // The regression itself, stated as a rule rather than an anecdote: SelfOnly compares the
            // caller terminal against the BILLER's actor, so it is a closed door for every bill. If this
            // test ever passes, EntityKind.Bill has stopped resolving to the biller and the gate on the
            // form endpoint needs rethinking.
            var outcome = await RunBillFilterAsync(
                TerminalCallerRule.SelfOnly, Standalone, BillInCatalogue);

            outcome.Allowed.ShouldBeFalse();
            outcome.StatusCode.ShouldBe(403);
        }

        [Fact]
        public void TheFormEndpointUsesWithinCatalogue_AndNothingElseDoes()
        {
            var form = typeof(DeclarativeBillFlowController)
                .GetMethod(nameof(DeclarativeBillFlowController.GetFormByBillIdAsync))
                .ShouldNotBeNull()
                .GetCustomAttribute<RequireActorAccessAttribute>()
                .ShouldNotBeNull();

            form.TerminalRule.ShouldBe(TerminalCallerRule.WithinCatalogue);
            form.EntityKind.ShouldBe(ActorEntityKind.Bill);
            form.EntityIdArgument.ShouldBe("billId");

            // Its sibling is unchanged: the catalogue read is scoped by actor, not by bill.
            typeof(DeclarativeBillFlowController)
                .GetMethod(nameof(DeclarativeBillFlowController.GetBillersWithBillsByActorAsync))
                .ShouldNotBeNull()
                .GetCustomAttribute<RequireActorAccessAttribute>()
                .ShouldNotBeNull()
                .TerminalRule.ShouldBe(TerminalCallerRule.WithinChainOrHosted);
        }

        [Fact]
        public void ABillWithNoActiveForm_IsA404_NotThe403TheGateAnswers()
        {
            // The other half of "a refusal must read as a refusal". Once the gate lets an entitled bill
            // through, a bill that simply has no form must not answer with the gate's own status — that
            // is how bill 05 on .132 looked exactly like a permission problem on 2026-09-15.
            var options = new AbpExceptionHttpStatusCodeOptions();
            MerchantConfigurationHttpStatusCodes.Apply(options);

            options.ErrorCodeToHttpStatusCodeMappings[MerchantConfigurationDomainErrorCodes.FormNotFound]
                .ShouldBe(System.Net.HttpStatusCode.NotFound);
        }

        /// <summary>
        /// The same real filter, over a Bill-kind target: the resolver maps the bill to its biller's actor
        /// (as the production one does) and a substituted <see cref="IBillsAppService"/> stands in for the
        /// catalogue walk, holding exactly one bill.
        /// </summary>
        private static async Task<FilterOutcome> RunBillFilterAsync(
            TerminalCallerRule rule, Guid callerTerminalId, Guid billId)
        {
            var resolver = Substitute.For<IActorAccessResolver>();
            resolver.ResolveEntityActorIdAsync(ActorEntityKind.Bill, Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns(BillerActorId);
            resolver.ResolveAncestryChainAsync(Standalone, Arg.Any<CancellationToken>())
                .Returns<IReadOnlyCollection<Guid>>(new[] { Standalone, PdvActorId, OperatorActorId });
            resolver.ResolveHostedTerminalIdsAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
                .Returns<IReadOnlyCollection<Guid>>(Array.Empty<Guid>());

            var bills = Substitute.For<IBillsAppService>();
            bills.GetBillsByActorCoreAsync(callerTerminalId, "TERMINAL", Arg.Any<PagedAndSortedResultRequestDto>())
                .Returns(new PagedResultDto<BillDto>(1, new List<BillDto>
                {
                    new() { Id = BillInCatalogue, Reference = "BILL-IN", BillerId = BillerActorId }
                }));

            var currentUser = Substitute.For<ICurrentUser>();
            currentUser.Roles.Returns(Array.Empty<string>());

            var principalAccessor = Substitute.For<ICurrentPrincipalAccessor>();
            principalAccessor.Principal.Returns(new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(POSClaimTypes.TerminalId, callerTerminalId.ToString()) }, "Test")));

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(currentUser);
            services.AddSingleton(principalAccessor);
            services.AddSingleton(resolver);
            services.AddSingleton(bills);

            var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
            httpContext.Request.Method = HttpMethods.Post;   // not a GET: the cmiuser read-across shortcut
                                                             // must not be what decides this test

            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            var executing = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?> { ["billId"] = billId },
                controller: new object());

            var continued = false;
            await new RequireActorAccessAttribute
                {
                    EntityKind = ActorEntityKind.Bill,
                    EntityIdArgument = "billId",
                    TerminalRule = rule
                }
                .OnActionExecutionAsync(executing, () =>
                {
                    continued = true;
                    return Task.FromResult(new ActionExecutedContext(
                        actionContext, new List<IFilterMetadata>(), controller: new object()));
                });

            return new FilterOutcome(continued, (executing.Result as ObjectResult)?.StatusCode);
        }

        // --- filter plumbing --------------------------------------------------------------------------

        private sealed record FilterOutcome(bool Allowed, int? StatusCode);

        /// <summary>
        /// Runs the REAL <see cref="RequireActorAccessAttribute"/> over a synthetic action with a single
        /// <c>entityId</c> argument, under a terminal session, and reports whether the pipeline continued.
        /// The hierarchy answers come from a substituted <see cref="IActorAccessResolver"/> shaped like the
        /// fleet: HOST-A carries HOSTED-A1, HOST-B carries HOSTED-B1, and STANDALONE has its own chain.
        /// </summary>
        private static async Task<FilterOutcome> RunFilterAsync(
            TerminalCallerRule rule, Guid callerTerminalId, Guid targetActorId)
        {
            var resolver = Substitute.For<IActorAccessResolver>();
            resolver.ResolveAncestryChainAsync(Standalone, Arg.Any<CancellationToken>())
                .Returns<IReadOnlyCollection<Guid>>(new[] { Standalone, PdvActorId, OperatorActorId });
            resolver.ResolveAncestryChainAsync(HostA, Arg.Any<CancellationToken>())
                .Returns<IReadOnlyCollection<Guid>>(new[] { HostA });   // a box's chain does NOT contain its merchants
            resolver.ResolveHostedTerminalIdsAsync(HostA, Arg.Any<CancellationToken>())
                .Returns<IReadOnlyCollection<Guid>>(new[] { HostedA1 });
            resolver.ResolveHostedTerminalIdsAsync(Standalone, Arg.Any<CancellationToken>())
                .Returns<IReadOnlyCollection<Guid>>(Array.Empty<Guid>());

            var currentUser = Substitute.For<ICurrentUser>();
            currentUser.Roles.Returns(Array.Empty<string>());

            var principalAccessor = Substitute.For<ICurrentPrincipalAccessor>();
            principalAccessor.Principal.Returns(new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(POSClaimTypes.TerminalId, callerTerminalId.ToString()) }, "Test")));

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(currentUser);
            services.AddSingleton(principalAccessor);
            services.AddSingleton(resolver);

            var httpContext = new DefaultHttpContext { RequestServices = services.BuildServiceProvider() };
            httpContext.Request.Method = HttpMethods.Post;  // not a GET: the cmiuser read-across shortcut
                                                            // must not be what decides this test

            var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
            var executing = new ActionExecutingContext(
                actionContext,
                new List<IFilterMetadata>(),
                new Dictionary<string, object?> { ["entityId"] = targetActorId },
                controller: new object());

            var continued = false;
            await new RequireActorAccessAttribute { ActorIdArgument = "entityId", TerminalRule = rule }
                .OnActionExecutionAsync(executing, () =>
                {
                    continued = true;
                    return Task.FromResult(new ActionExecutedContext(
                        actionContext, new List<IFilterMetadata>(), controller: new object()));
                });

            return new FilterOutcome(continued, (executing.Result as ObjectResult)?.StatusCode);
        }

        // --- the catalogue harness --------------------------------------------------------------------

        /// <summary>
        /// A REAL <see cref="BillsAppService"/> over substituted collaborators. The POS directory is the
        /// real <see cref="POSAuthenticationService"/> on top of a substituted gRPC client (its methods
        /// are non-virtual, so it cannot itself be substituted), which is the same trick the Payment
        /// characterization harness uses.
        /// </summary>
        private sealed class CatalogueHarness
        {
            private readonly POSAuthenticationPublic.POSAuthenticationPublicClient _posGrpc =
                Substitute.For<POSAuthenticationPublic.POSAuthenticationPublicClient>();

            public IBillGroupsAppService BillGroups { get; } = Substitute.For<IBillGroupsAppService>();

            public IPointsOfServicesAppService Pdvs { get; } = Substitute.For<IPointsOfServicesAppService>();

            /// <summary>
            /// The Fatourati aggregator. Left UNCONFIGURED on purpose in most tests: a bare substitute
            /// returns null, which the extractive flow reads as "the upstream query came back with
            /// nothing" — the exact response that used to make the host refusal disappear.
            /// </summary>
            public IFatouratiGetBillsService Aggregator { get; } = Substitute.For<IFatouratiGetBillsService>();

            /// <summary>The billers half of the same aggregator, for the mirror route.</summary>
            public IFatouratiGetBillersService BillersAggregator { get; } =
                Substitute.For<IFatouratiGetBillersService>();

            public BillsAppService Service { get; }

            /// <summary>
            /// The extractive BILLERS route. A real <see cref="BillersAppService"/> over the same fake
            /// POS directory, so both extractive entry points are driven by one topology.
            /// </summary>
            public BillersAppService Billers { get; }

            public CatalogueHarness()
            {
                var objectMapper = Substitute.For<IObjectMapper>();
                var billRepository = Substitute.For<IBillRepository>();
                var billerRepository = Substitute.For<IBillerRepository>();
                var pdvRepository = Substitute.For<IPointsOfServiceRepository>();
                var actorRepository = Substitute.For<CMIBills.MerchantConfiguration.Actors.IActorRepository>();
                var actorTypeRepository = Substitute.For<CMIBills.MerchantConfiguration.ActorTypes.IActorTypeRepository>();

                // S1.2 (ADR-006): the extractive routes now DERIVE the Fatourati AquereurID from the terminal's
                // PDV instead of trusting request.OperatorCode. A real resolver over the same fake directory, so
                // the topology these tests already describe is the one the merchant is derived from.
                _pdvRepository = pdvRepository;
                _actorRepository = actorRepository;
                var owningOperatorResolver = new OwningOperatorResolver(
                    new POSAuthenticationService(_posGrpc, NullLogger<POSAuthenticationService>.Instance, objectMapper),
                    pdvRepository,
                    actorRepository,
                    new ConfigurationBuilder().Build(),
                    NullLogger<OwningOperatorResolver>.Instance);

                void RegisterExtras(IServiceCollection s) => s.AddSingleton<IOwningOperatorResolver>(owningOperatorResolver);

                Service = new BillsAppService(
                    billRepository,
                    new BillManager(billRepository),
                    Aggregator,
                    objectMapper,
                    Pdvs,
                    new POSAuthenticationService(_posGrpc, NullLogger<POSAuthenticationService>.Instance, objectMapper),
                    BillGroups,
                    billerRepository,
                    new PointsOfServiceManager(
                        pdvRepository,
                        Substitute.For<CMIBills.MerchantConfiguration.Actors.IActorRepository>(),
                        Substitute.For<CMIBills.MerchantConfiguration.ActorTypes.IActorTypeRepository>(),
                        new POSAuthenticationService(_posGrpc, NullLogger<POSAuthenticationService>.Instance, objectMapper)),
                    Substitute.For<IFileParserService>(),
                    Substitute.For<IServiceScopeFactory>())
                {
                    LazyServiceProvider = TpeFixtures.LazyServices(RegisterExtras)
                };

                Billers = new BillersAppService(
                    billerRepository,
                    new BillerManager(billerRepository, actorRepository, actorTypeRepository),
                    BillersAggregator,
                    objectMapper,
                    NullLogger<BillersAppService>.Instance,
                    new CMIBills.MerchantConfiguration.Actors.ActorManager(actorRepository),
                    actorTypeRepository,
                    actorRepository,
                    Substitute.For<IBillsAppService>(),
                    new PointsOfServiceManager(
                        pdvRepository,
                        actorRepository,
                        actorTypeRepository,
                        new POSAuthenticationService(_posGrpc, NullLogger<POSAuthenticationService>.Instance, objectMapper)),
                    new POSAuthenticationService(_posGrpc, NullLogger<POSAuthenticationService>.Instance, objectMapper))
                {
                    LazyServiceProvider = TpeFixtures.LazyServices(RegisterExtras)
                };

                // Nothing found unless a test says otherwise: an accidental empty answer must not be
                // mistaken for the fallback under test.
                //
                // Stubbed on the CORE overload, because that is the one the walk calls. The gated
                // GetBillsByGroupCodeAsync is deliberately left unstubbed so that a walk which reached for
                // it would fail loudly here rather than quietly return nothing — see
                // TheWalkNeverCallsTheGatedBillGroupRead.
                BillGroups.GetBillsByGroupCodeCoreAsync(Arg.Any<string>(), Arg.Any<PagedAndSortedResultRequestDto>())
                    .Returns(new PagedResultDto<BillDto>(0, new List<BillDto>()));
            }

            /// <summary>The code the extractive routes name a terminal by, wired in <see cref="GivenTerminal"/>.</summary>
            public const string TerminalCode = "TRM-UNDER-TEST";

            private readonly IPointsOfServiceRepository _pdvRepository;
            private readonly CMIBills.MerchantConfiguration.Actors.IActorRepository _actorRepository;

            public void GivenHostTerminal(Guid terminalId) =>
                GivenTerminal(terminalId, pdvId: string.Empty, parentTerminalId: string.Empty, billGroupId: string.Empty);

            public void GivenHostedTerminal(Guid terminalId, Guid hostTerminalId, string billGroupId) =>
                GivenTerminal(terminalId, PdvActorId.ToString(), hostTerminalId.ToString(), billGroupId);

            public void GivenStandaloneTerminal(Guid terminalId, string billGroupId) =>
                GivenTerminal(terminalId, PdvActorId.ToString(), parentTerminalId: string.Empty, billGroupId: billGroupId);

            private void GivenTerminal(Guid terminalId, string pdvId, string parentTerminalId, string billGroupId)
            {
                var response = new GetTerminalByCodeResponse
                {
                    Id = terminalId.ToString(),
                    ActorId = terminalId.ToString(),
                    PdvId = pdvId,
                    ParentTerminalId = parentTerminalId,
                    ParentActorId = OperatorActorId.ToString(),
                    BillGroupId = billGroupId
                };

                _posGrpc
                    .GetTerminalByIdAsync(Arg.Any<GetTerminalByIdRequest>(), Arg.Any<Metadata>(),
                        Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                    .Returns(_ => UnaryCall(response));

                // The extractive routes name the terminal by CODE, not by id — the same row answers both.
                _posGrpc
                    .GetTerminalByCodeAsync(Arg.Any<GetTerminalByCodeRequest>(), Arg.Any<Metadata>(),
                        Arg.Any<DateTime?>(), Arg.Any<CancellationToken>())
                    .Returns(ci => UnaryCall(
                        ci.Arg<GetTerminalByCodeRequest>().Code == TerminalCode ? response : null!));

                // S1.2: the merchant chain the derivation walks — PDV row and its owning operator actor.
                // A HOST terminal deliberately gets none: it has no PDV, and it is refused before the
                // derivation is ever reached.
                if (!string.IsNullOrEmpty(pdvId) && Guid.TryParse(pdvId, out var pdvActorId))
                {
                    var pdv = (PointsOfService)Activator.CreateInstance(typeof(PointsOfService), nonPublic: true)!;
                    pdv.ActorId = pdvActorId;
                    pdv.ParentActorId = OperatorActorId;
                    _pdvRepository.GetByActorIdAsync(pdvActorId, Arg.Any<CancellationToken>()).Returns(pdv);

                    var operatorActor = (CMIBills.MerchantConfiguration.Actors.Actor)Activator.CreateInstance(
                        typeof(CMIBills.MerchantConfiguration.Actors.Actor), nonPublic: true)!;
                    operatorActor.Code = DerivedOperatorCode;
                    operatorActor.Name = "Operator under test";
                    _actorRepository.FindAsync(OperatorActorId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
                        .Returns(operatorActor);
                }
            }

            /// <summary>The operator code the derivation must produce for every non-host terminal here.</summary>
            public const string DerivedOperatorCode = "OP-DERIVED";

            public void GivenPdv(Guid pdvActorId, Guid parentActorId, string billGroupId)
            {
                Pdvs.GetPdvByActorIdAsync(pdvActorId).Returns(new PdvInfoDto
                {
                    ActorId = pdvActorId.ToString(),
                    ParentActorId = parentActorId.ToString(),
                    BillGroupId = billGroupId
                });
            }

            public void GivenBillGroup(string groupCode, string billReference)
            {
                BillGroups.GetBillsByGroupCodeCoreAsync(groupCode, Arg.Any<PagedAndSortedResultRequestDto>())
                    .Returns(new PagedResultDto<BillDto>(1, new List<BillDto>
                    {
                        new() { Id = Guid.NewGuid(), Reference = billReference, BillerId = Guid.NewGuid() }
                    }));
            }

            private static AsyncUnaryCall<T> UnaryCall<T>(T response) =>
                new(Task.FromResult(response),
                    Task.FromResult(new Metadata()),
                    () => Status.DefaultSuccess,
                    () => new Metadata(),
                    () => { });
        }
    }
}
