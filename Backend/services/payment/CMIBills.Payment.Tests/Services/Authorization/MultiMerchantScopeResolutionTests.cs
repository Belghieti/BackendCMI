// ---------------------------------------------------------------------------------------------
// EPIC 6 / S6.4 — reading back what a box took.
//
// A box authenticates; the merchants standing on it take the money. The payments are keyed on the
// MERCHANT's terminal id (E6/S6.1), so the box's own chain — itself, its PDV, its operator — does
// not contain them, and a box could take a payment it could not then read back.
//
// Two surfaces, deliberately separate:
//
//   * the LIST/READ scope (IAccessibleActorScopeResolver), which is what
//     PaymentsAppService.GetPaymentByReferenceAsync gates on. Widened for a terminal session to
//     include the merchants standing on that box.
//
//   * the per-item filter RequireActorAccessAttribute, which gains a new TerminalCallerRule value
//     — WithinChainOrHosted — for endpoints whose target is an ACTOR ID in the route.
//     SelfOnly and WithinChain keep their exact meaning; the tests below pin that too, because a
//     silent widening of either would be the actual regression risk of this story.
//
// Both resolve the parent link PER REQUEST. No token names a hosted terminal, so detaching one takes
// effect on the very next call rather than at the next token mint.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Authentication.POS.Authentication;
using CMIBills.Payment.Data;
using CMIBills.Payment.Data.Authorization;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Services.Authorization;
using CMIBills.Payment.Tests.Services.Payments;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Authorization
{
    public class MultiMerchantScopeResolutionTests : TerminalKeyedReadCharacterizationBase
    {
        // One box carrying two merchants, plus a second box carrying one, plus a standalone terminal —
        // the same shape the payment-binding tests use, expressed in the shared Terminals projection.
        private static readonly Guid HostA = Guid.Parse("d0000000-0000-4000-8000-0000000000a0");
        private static readonly Guid HostedA1 = Guid.Parse("d0000000-0000-4000-8000-0000000000a1");
        private static readonly Guid HostedA2 = Guid.Parse("d0000000-0000-4000-8000-0000000000a2");
        private static readonly Guid HostB = Guid.Parse("d0000000-0000-4000-8000-0000000000b0");
        private static readonly Guid HostedB1 = Guid.Parse("d0000000-0000-4000-8000-0000000000b1");

        private static readonly Guid Standalone = Guid.Parse("d0000000-0000-4000-8000-0000000000c0");
        private static readonly Guid PdvActorId = Guid.Parse("d0000000-0000-4000-8000-0000000000d0");
        private static readonly Guid OperatorActorId = Guid.Parse("d0000000-0000-4000-8000-0000000000e0");

        private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
        private readonly ICurrentPrincipalAccessor _principalAccessor = Substitute.For<ICurrentPrincipalAccessor>();

        private AccessibleActorScopeResolver CreateResolver() => new(
            _currentUser,
            _principalAccessor,
            ServiceProvider.GetRequiredService<IActorAccessResolver>(),
            ServiceProvider.GetRequiredService<IActorHierarchyReadRepository>(),
            NullLogger<AccessibleActorScopeResolver>.Instance);

        // =========================================================================================
        // The downward probe itself.
        // =========================================================================================

        [Fact]
        public async Task HostedTerminalsOfABox_AreResolvedFromTheParentLink()
        {
            await GivenTheFleetAsync();

            var hosted = await WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<IActorAccessResolver>().ResolveHostedTerminalIdsAsync(HostA));

            hosted.OrderBy(g => g).ShouldBe(new[] { HostedA1, HostedA2 }.OrderBy(g => g));
            hosted.ShouldNotContain(HostedB1);
            hosted.ShouldNotContain(HostA);
        }

        [Fact]
        public async Task HostedTerminalsOfAStandaloneTerminal_IsEmpty()
        {
            await GivenTheFleetAsync();

            var hosted = await WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<IActorAccessResolver>().ResolveHostedTerminalIdsAsync(Standalone));

            hosted.ShouldBeEmpty();
        }

        [Fact]
        public async Task ADetachedMerchant_StopsBeingResolvedAsSoonAsItsRowIsDeleted()
        {
            await GivenTheFleetAsync();
            await SoftDeleteTerminalAsync(HostedA2);

            var hosted = await WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<IActorAccessResolver>().ResolveHostedTerminalIdsAsync(HostA));

            hosted.ShouldBe(new[] { HostedA1 });
        }

        [Fact]
        public async Task TheUpwardChainIsUnchanged_ABoxDoesNotAcquireItsMerchantsAsAncestors()
        {
            // ResolveAncestryChainAsync is what SelfOnly and WithinChain are defined in terms of, so it
            // must answer exactly what it answered before: a box's chain is the box (its PDV is null and
            // it has no operator of its own beyond the row's ParentActorId).
            await GivenTheFleetAsync();

            var chain = await WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<IActorAccessResolver>().ResolveAncestryChainAsync(HostA));

            chain.ShouldNotContain(HostedA1);
            chain.ShouldNotContain(HostedA2);
        }

        // =========================================================================================
        // The read scope GetPaymentByReferenceAsync gates on.
        // =========================================================================================

        [Fact]
        public async Task BoxSession_ScopeCoversTheMerchantsStandingOnIt()
        {
            await GivenTheFleetAsync();
            GivenTerminalSession(HostA);

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());

            scope.IsUnrestricted.ShouldBeFalse();
            scope.ActorIds.ShouldContain(HostA);
            scope.ActorIds.ShouldContain(HostedA1);
            scope.ActorIds.ShouldContain(HostedA2);

            // And no further: another box's merchant is not in scope, even though it is a hosted row.
            scope.ActorIds.ShouldNotContain(HostedB1);
            scope.ActorIds.ShouldNotContain(HostB);
        }

        /// <summary>
        /// ACCEPTED DECISION, pinned so it cannot drift back by accident.
        ///
        /// <para>
        /// Review finding E6-F1 observed that the S6.4 widening lives in the SHARED resolver, so it
        /// reaches the ActorPaymentModes and ActorPaymentMethods list endpoints as well as the
        /// payment read the story asked for — meaning a box can enumerate its merchants' enabled
        /// methods, fees and limits. That was escalated as a product question and answered on
        /// 2026-08-25: a box belongs to ONE commercial owner, so there is no merchant-to-merchant
        /// confidentiality boundary here. The widening is intended. PRD decision D1 is closed
        /// box-wide and FR-32 is updated to match.
        /// </para>
        ///
        /// <para>
        /// This test exists because "accepted" and "nobody noticed" look identical in a codebase six
        /// months from now. Every caller of this resolver gets the box-wide scope on purpose; if
        /// someone later narrows it to satisfy a different reading of FR-32, this goes red and they
        /// have to come and read the decision rather than guess at it.
        /// </para>
        /// </summary>
        [Fact]
        public async Task BoxSession_TheWideningIsSharedByEveryCallerOfThisResolver_AndThatIsIntended()
        {
            await GivenTheFleetAsync();
            GivenTerminalSession(HostA);

            // One resolver, one scope — this is the exact value the payment read AND both catalogue
            // list endpoints receive. There is no per-call-site narrowing, deliberately.
            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());

            scope.ActorIds.ShouldContain(HostedA1);
            scope.ActorIds.ShouldContain(HostedA2);

            // The boundary that IS defended: the box next door. Accepting box-wide visibility for the
            // merchants on THIS box says nothing about anyone else's.
            scope.ActorIds.ShouldNotContain(HostedB1);
        }

        [Fact]
        public async Task StandaloneSession_ScopeIsExactlyItsOwnChain()
        {
            await GivenTheFleetAsync();
            GivenTerminalSession(Standalone);

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());

            scope.ActorIds.OrderBy(g => g)
                .ShouldBe(new[] { Standalone, PdvActorId, OperatorActorId }.OrderBy(g => g));
        }

        [Fact]
        public async Task BoxSession_ReadsBackAPaymentItsMerchantTook()
        {
            // The end-to-end point of S6.4: the payment is keyed on the MERCHANT's terminal id, and the
            // box that authenticated can still read it by reference.
            await GivenTheFleetAsync();
            await InsertPaymentAsync(NewPayment("REF-HOSTED-A1", HostedA1, PaymentStatus.Completed, 1500m));
            GivenTerminalSession(HostA);

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());
            ScopeResolver.ResolveForCurrentCallerAsync(Arg.Any<CancellationToken>()).Returns(scope);

            var dto = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-HOSTED-A1"));

            dto.Reference.ShouldBe("REF-HOSTED-A1");
            dto.TerminalId.ShouldBe(HostedA1);
            dto.TotalAmount.ShouldBe(1500m);
        }

        [Fact]
        public async Task BoxSession_AnotherBoxsMerchantsPayment_StillReturnsTodaysExactNotFoundResponse()
        {
            // No new disclosure: out of scope is indistinguishable from a reference that never existed.
            await GivenTheFleetAsync();
            await InsertPaymentAsync(NewPayment("REF-HOSTED-B1", HostedB1));
            GivenTerminalSession(HostA);

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());
            ScopeResolver.ResolveForCurrentCallerAsync(Arg.Any<CancellationToken>()).Returns(scope);

            var hidden = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-HOSTED-B1")));
            var absent = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-NEVER-EXISTED")));

            hidden.Code.ShouldBe(PaymentErrorCodes.PAYMENT_NOT_FOUND);
            hidden.Code.ShouldBe(absent.Code);
            hidden.Message.ShouldBe(absent.Message);
            hidden.Details.ShouldBe(absent.Details);
            hidden.Data.Count.ShouldBe(absent.Data.Count);
            hidden.Data.Count.ShouldBe(0);
        }

        [Fact]
        public async Task DetachingAMerchant_ClosesTheBoxsReadOfItsPaymentsOnTheVeryNextRequest()
        {
            // The token is untouched throughout. This is the property the "resolve at check" rule buys.
            await GivenTheFleetAsync();
            await InsertPaymentAsync(NewPayment("REF-HOSTED-A2", HostedA2));
            GivenTerminalSession(HostA);

            var before = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());
            before.ActorIds.ShouldContain(HostedA2);

            await SoftDeleteTerminalAsync(HostedA2);

            var after = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());
            after.ActorIds.ShouldNotContain(HostedA2);

            ScopeResolver.ResolveForCurrentCallerAsync(Arg.Any<CancellationToken>()).Returns(after);
            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().GetPaymentByReferenceAsync("REF-HOSTED-A2")));
            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_NOT_FOUND);
        }

        // =========================================================================================
        // TerminalCallerRule — the per-item filter.
        // =========================================================================================

        [Fact]
        public async Task WithinChainOrHosted_LetsABoxActOnAMerchantStandingOnIt()
        {
            await GivenTheFleetAsync();

            var reached = await RunFilterAsync(TerminalCallerRule.WithinChainOrHosted, callerTerminalId: HostA, targetActorId: HostedA1);

            reached.Allowed.ShouldBeTrue();
        }

        [Fact]
        public async Task WithinChainOrHosted_StillRefusesAnotherBoxsMerchant()
        {
            await GivenTheFleetAsync();

            var reached = await RunFilterAsync(TerminalCallerRule.WithinChainOrHosted, callerTerminalId: HostA, targetActorId: HostedB1);

            reached.Allowed.ShouldBeFalse();
            reached.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task WithinChain_IsUnchanged_AndDoesNotReachAHostedTerminal()
        {
            // The whole reason the new value is a separate enum member. If this ever goes green the two
            // rules have been merged and every WithinChain endpoint has silently widened.
            await GivenTheFleetAsync();

            var reached = await RunFilterAsync(TerminalCallerRule.WithinChain, callerTerminalId: HostA, targetActorId: HostedA1);

            reached.Allowed.ShouldBeFalse();
            reached.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task SelfOnly_IsUnchanged_AndDoesNotReachAHostedTerminal()
        {
            await GivenTheFleetAsync();

            var reached = await RunFilterAsync(TerminalCallerRule.SelfOnly, callerTerminalId: HostA, targetActorId: HostedA1);

            reached.Allowed.ShouldBeFalse();
            reached.StatusCode.ShouldBe(StatusCodes.Status403Forbidden);
        }

        [Fact]
        public async Task EveryRule_StillLetsATerminalActOnItself()
        {
            await GivenTheFleetAsync();

            foreach (var rule in new[]
                     {
                         TerminalCallerRule.SelfOnly,
                         TerminalCallerRule.WithinChain,
                         TerminalCallerRule.WithinChainOrHosted
                     })
            {
                (await RunFilterAsync(rule, callerTerminalId: Standalone, targetActorId: Standalone))
                    .Allowed.ShouldBeTrue($"rule {rule} refused a terminal acting on itself");
            }
        }

        [Fact]
        public async Task WithinChainOrHosted_StillReachesTheCallersOwnAncestors()
        {
            // The new value is WithinChain PLUS one step down, not INSTEAD of it.
            await GivenTheFleetAsync();

            (await RunFilterAsync(TerminalCallerRule.WithinChainOrHosted, Standalone, PdvActorId)).Allowed.ShouldBeTrue();
            (await RunFilterAsync(TerminalCallerRule.WithinChainOrHosted, Standalone, OperatorActorId)).Allowed.ShouldBeTrue();
        }

        // --- filter plumbing ----------------------------------------------------------------------

        private sealed record FilterOutcome(bool Allowed, int? StatusCode);

        /// <summary>
        /// Runs the real <see cref="RequireActorAccessAttribute"/> over a synthetic action with a single
        /// <c>actorId</c> argument, under a terminal session, and reports whether the pipeline continued.
        /// </summary>
        private Task<FilterOutcome> RunFilterAsync(TerminalCallerRule rule, Guid callerTerminalId, Guid targetActorId) =>
            WithUnitOfWorkAsync(async () =>
            {
                var principal = new ClaimsPrincipal(new ClaimsIdentity(
                    new[] { new Claim(POSClaimTypes.TerminalId, callerTerminalId.ToString()) }, "Test"));

                using (ServiceProvider.GetRequiredService<ICurrentPrincipalAccessor>().Change(principal))
                {
                    var httpContext = new DefaultHttpContext { RequestServices = ServiceProvider };
                    httpContext.Request.Method = HttpMethods.Post; // not a GET: the cmiuser read-across
                                                                   // shortcut must not decide this test

                    var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
                    var executing = new ActionExecutingContext(
                        actionContext,
                        new List<IFilterMetadata>(),
                        new Dictionary<string, object?> { ["actorId"] = targetActorId },
                        controller: new object());

                    var continued = false;
                    await new RequireActorAccessAttribute { TerminalRule = rule }
                        .OnActionExecutionAsync(executing, () =>
                        {
                            continued = true;
                            return Task.FromResult(new ActionExecutedContext(
                                actionContext, new List<IFilterMetadata>(), controller: new object()));
                        });

                    return new FilterOutcome(continued, (executing.Result as ObjectResult)?.StatusCode);
                }
            });

        // --- the shared Terminals / PointsOfServices projections ------------------------------------
        //
        // Excluded from migrations (Payment does not own them), so the test host does not create them.
        // Created here with the post-S2.2 shape: nullable PdvId, self-referencing ParentTerminalId.

        private void GivenTerminalSession(Guid terminalId)
        {
            _currentUser.Roles.Returns(Array.Empty<string>());
            _principalAccessor.Principal.Returns(new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(POSClaimTypes.TerminalId, terminalId.ToString()) }, "Test")));
        }

        private async Task GivenTheFleetAsync()
        {
            await CreateHierarchyTablesAsync();

            // Hosts: no PDV, no parent.
            await InsertTerminalAsync(HostA, HostA, pdvId: null, OperatorActorId, parentTerminalId: null);
            await InsertTerminalAsync(HostB, HostB, pdvId: null, OperatorActorId, parentTerminalId: null);

            // Merchants standing on them: a PDV and a parent.
            await InsertTerminalAsync(HostedA1, HostedA1, PdvActorId, OperatorActorId, parentTerminalId: HostA);
            await InsertTerminalAsync(HostedA2, HostedA2, PdvActorId, OperatorActorId, parentTerminalId: HostA);
            await InsertTerminalAsync(HostedB1, HostedB1, PdvActorId, OperatorActorId, parentTerminalId: HostB);

            // And the fleet as it is today: a PDV and no parent.
            await InsertTerminalAsync(Standalone, Standalone, PdvActorId, OperatorActorId, parentTerminalId: null);

            await InsertPdvAsync(PdvActorId, OperatorActorId);
        }

        private Task CreateHierarchyTablesAsync() => WithUnitOfWorkAsync(async () =>
        {
            var db = await ServiceProvider.GetRequiredService<IDbContextProvider<PaymentDbContext>>().GetDbContextAsync();
            await db.Database.ExecuteSqlRawAsync(
                @"CREATE TABLE IF NOT EXISTS ""Terminals"" (
                      ""Id"" TEXT NOT NULL,
                      ""ActorId"" TEXT NOT NULL,
                      ""PdvId"" TEXT NULL,
                      ""ParentActorId"" TEXT NOT NULL,
                      ""ParentTerminalId"" TEXT NULL,
                      ""IsDeleted"" INTEGER NOT NULL);");
            await db.Database.ExecuteSqlRawAsync(
                @"CREATE TABLE IF NOT EXISTS ""PointsOfServices"" (
                      ""ActorId"" TEXT NOT NULL,
                      ""ParentActorId"" TEXT NULL);");
        });

        private Task InsertTerminalAsync(Guid id, Guid actorId, Guid? pdvId, Guid parentActorId, Guid? parentTerminalId) =>
            WithUnitOfWorkAsync(async () =>
            {
                var db = await ServiceProvider.GetRequiredService<IDbContextProvider<PaymentDbContext>>().GetDbContextAsync();

                // GUIDs are BOUND, never inlined: Microsoft.Data.Sqlite writes them as UPPERCASE TEXT, so a
                // lowercase string literal would never match the parameter EF binds when querying. The
                // absent ones become a literal NULL instead — ExecuteSqlRaw has no store mapping for a
                // null/DBNull argument, and NULL is what the column actually holds for a Host.
                var args = new List<object>();
                string Bind(Guid value)
                {
                    args.Add(value);
                    return "{" + (args.Count - 1) + "}";
                }
                string BindOrNull(Guid? value) => value.HasValue ? Bind(value.Value) : "NULL";

                var sql =
                    @"INSERT INTO ""Terminals""
                          (""Id"",""ActorId"",""PdvId"",""ParentActorId"",""ParentTerminalId"",""IsDeleted"")
                      VALUES (" + Bind(id) + "," + Bind(actorId) + "," + BindOrNull(pdvId) + ","
                        + Bind(parentActorId) + "," + BindOrNull(parentTerminalId) + ",0);";

                await db.Database.ExecuteSqlRawAsync(sql, args.ToArray());
            });

        private Task SoftDeleteTerminalAsync(Guid id) => WithUnitOfWorkAsync(async () =>
        {
            var db = await ServiceProvider.GetRequiredService<IDbContextProvider<PaymentDbContext>>().GetDbContextAsync();
            await db.Database.ExecuteSqlRawAsync(
                @"UPDATE ""Terminals"" SET ""IsDeleted"" = 1 WHERE ""Id"" = {0};", id);
        });

        private Task InsertPdvAsync(Guid actorId, Guid parentActorId) => WithUnitOfWorkAsync(async () =>
        {
            var db = await ServiceProvider.GetRequiredService<IDbContextProvider<PaymentDbContext>>().GetDbContextAsync();
            await db.Database.ExecuteSqlRawAsync(
                @"INSERT INTO ""PointsOfServices"" (""ActorId"",""ParentActorId"") VALUES ({0},{1});",
                actorId, parentActorId);
        });
    }
}
