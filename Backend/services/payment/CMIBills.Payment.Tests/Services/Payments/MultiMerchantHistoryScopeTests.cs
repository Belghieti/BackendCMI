// ---------------------------------------------------------------------------------------------
// EPIC 8 / S8.1 — payment history on a multi-merchant box (decision D1).
//
// A box authenticates; the merchants standing on it take the money, and each payment is keyed on the
// MERCHANT's terminal id (E6/S6.1). History was an equality test against the session's terminal id,
// so a box asking for its history got HTTP 200 with an empty page — a silent, plausible-looking
// answer that is wrong. D1 settles it: history is the caller's WHOLE BOX, the host plus every hosted
// terminal standing on it.
//
// Two properties are load-bearing here, and the tests are split along them:
//
//   * the WIDENING is real — a box sees rows keyed on ids that are not its own, with values;
//   * the widening is BOUNDED — another box's merchant is not in it, a detached merchant leaves it
//     on the very next request, and a STANDALONE terminal's set is byte-for-byte what it was. That
//     last one is what PaymentHistoryCharacterizationTests holds, untouched, and it is the reason
//     this file never edits it.
//
// The scope is computed by the REAL AccessibleActorScopeResolver against a real (SQLite) Terminals
// projection, then handed to the app service through the harness substitute — so the ids the query
// runs on are the ids production would resolve, not ids a test author chose.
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
using CMIBills.Payment.Services.Dtos.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class MultiMerchantHistoryScopeTests : TerminalKeyedReadCharacterizationBase
    {
        private static readonly Guid HostA = Guid.Parse("e0000000-0000-4000-8000-0000000000a0");
        private static readonly Guid HostedA1 = Guid.Parse("e0000000-0000-4000-8000-0000000000a1");
        private static readonly Guid HostedA2 = Guid.Parse("e0000000-0000-4000-8000-0000000000a2");
        private static readonly Guid HostB = Guid.Parse("e0000000-0000-4000-8000-0000000000b0");
        private static readonly Guid HostedB1 = Guid.Parse("e0000000-0000-4000-8000-0000000000b1");
        private static readonly Guid Standalone = Guid.Parse("e0000000-0000-4000-8000-0000000000c0");

        private static readonly Guid PdvActorId = Guid.Parse("e0000000-0000-4000-8000-0000000000d0");
        private static readonly Guid OperatorActorId = Guid.Parse("e0000000-0000-4000-8000-0000000000e0");

        private AccessibleActorScopeResolver CreateResolver() => new(
            Substitute.For<ICurrentUser>(),
            Substitute.For<ICurrentPrincipalAccessor>(),
            ServiceProvider.GetRequiredService<IActorAccessResolver>(),
            ServiceProvider.GetRequiredService<IActorHierarchyReadRepository>(),
            NullLogger<AccessibleActorScopeResolver>.Instance);

        // =========================================================================================
        // The box set itself.
        // =========================================================================================

        [Fact]
        public async Task BoxSet_OfAHost_IsTheHostPlusEveryMerchantStandingOnIt()
        {
            await GivenTheFleetAsync();

            var box = await WithUnitOfWorkAsync(() => CreateResolver().ResolveBoxTerminalIdsAsync(HostA));

            box.OrderBy(g => g).ShouldBe(new[] { HostA, HostedA1, HostedA2 }.OrderBy(g => g));
        }

        [Fact]
        public async Task BoxSet_OfAStandaloneTerminal_IsExactlyThatTerminal()
        {
            // The whole fleet today takes this branch: one id in, one id out, so the history query it
            // produces is the same single-terminal predicate it has always produced.
            await GivenTheFleetAsync();

            var box = await WithUnitOfWorkAsync(() => CreateResolver().ResolveBoxTerminalIdsAsync(Standalone));

            box.ShouldBe(new[] { Standalone });
        }

        [Fact]
        public async Task BoxSet_OfAHostedTerminal_IsExactlyThatTerminal_AndNotItsSiblingOnTheSameBox()
        {
            // A merchant is not a box. Standing next to another merchant on the same hardware buys it
            // nothing: the expansion is one step DOWN from a host, never sideways.
            await GivenTheFleetAsync();

            var box = await WithUnitOfWorkAsync(() => CreateResolver().ResolveBoxTerminalIdsAsync(HostedA1));

            box.ShouldBe(new[] { HostedA1 });
            box.ShouldNotContain(HostedA2);
            box.ShouldNotContain(HostA);
        }

        [Fact]
        public async Task BoxSet_OfTheAllZerosTerminalId_IsPassedThroughUnchanged()
        {
            // The all-zeros claim is a pre-existing escape hatch on the history query (Epic 0 records
            // that it returns the whole table). It is passed through, not repaired here — repairing it
            // inside a scoping helper would be an unrelated behaviour change hidden in this story.
            await GivenTheFleetAsync();

            var box = await WithUnitOfWorkAsync(() => CreateResolver().ResolveBoxTerminalIdsAsync(Guid.Empty));

            box.ShouldBe(new[] { Guid.Empty });
        }

        // =========================================================================================
        // History through the app service.
        // =========================================================================================

        [Fact]
        public async Task History_ForABox_ReturnsTheRowsItsMerchantsTook_NotAnEmptyPage()
        {
            await GivenTheFleetAsync();
            await InsertPaymentAsync(NewPayment("A1-ONE", HostedA1, PaymentStatus.Completed, 1500m));
            await InsertPaymentAsync(NewPayment("A1-TWO", HostedA1, PaymentStatus.Completed, 250m));
            await InsertPaymentAsync(NewPayment("A2-ONE", HostedA2, PaymentStatus.Completed, 900m));
            await InsertPaymentAsync(NewPayment("B1-ONE", HostedB1, PaymentStatus.Completed, 4000m));

            await GivenTheCallerIsTheBoxAsync(HostA);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput()));

            // The failure mode this story exists to prevent is TotalCount == 0 with a 200, so the
            // assertion is on the rows and their values, not merely on the count.
            result.TotalCount.ShouldBe(3);
            result.Items.Select(i => i.Reference).OrderBy(r => r).ShouldBe(new[] { "A1-ONE", "A1-TWO", "A2-ONE" });
            result.Items.Single(i => i.Reference == "A1-ONE").TotalAmount.ShouldBe(1500m);
            result.Items.Single(i => i.Reference == "A2-ONE").TerminalId.ShouldBe(HostedA2);

            // Bounded: the other box's merchant is not in it, even though it is a hosted row too.
            result.Items.ShouldNotContain(i => i.Reference == "B1-ONE");
        }

        [Fact]
        public async Task History_ForABox_AlsoIncludesRowsKeyedOnTheBoxItself()
        {
            // A box does not settle (E6/S6.2), so it should own no payments — but rows keyed on it can
            // exist from before it became a box. The set is the box AND its merchants, so they show up
            // rather than becoming unreachable through the only history endpoint that could reach them.
            await GivenTheFleetAsync();
            await InsertPaymentAsync(NewPayment("HOST-LEGACY", HostA, PaymentStatus.Completed, 10m));
            await InsertPaymentAsync(NewPayment("A1-ONE", HostedA1, PaymentStatus.Completed, 20m));

            await GivenTheCallerIsTheBoxAsync(HostA);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput()));

            result.Items.Select(i => i.Reference).OrderBy(r => r).ShouldBe(new[] { "A1-ONE", "HOST-LEGACY" });
        }

        [Fact]
        public async Task History_ForAStandaloneTerminal_IsUnchanged_ItSeesOnlyItsOwnRows()
        {
            // The regression that matters. Same fleet, same code path, a caller that is not a box.
            await GivenTheFleetAsync();
            await InsertPaymentAsync(NewPayment("SOLO-ONE", Standalone, PaymentStatus.Completed, 700m));
            await InsertPaymentAsync(NewPayment("A1-ONE", HostedA1));
            await InsertPaymentAsync(NewPayment("HOST-LEGACY", HostA));

            await GivenTheCallerIsTheBoxAsync(Standalone);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput()));

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Reference.ShouldBe("SOLO-ONE");
            result.Items.Single().TotalAmount.ShouldBe(700m);
        }

        [Fact]
        public async Task History_ForAHostedTerminal_ShowsItsOwnRowsAndNotItsNeighboursOnTheSameBox()
        {
            await GivenTheFleetAsync();
            await InsertPaymentAsync(NewPayment("A1-ONE", HostedA1, PaymentStatus.Completed, 111m));
            await InsertPaymentAsync(NewPayment("A2-ONE", HostedA2, PaymentStatus.Completed, 222m));

            await GivenTheCallerIsTheBoxAsync(HostedA1);

            var result = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput()));

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Reference.ShouldBe("A1-ONE");
            result.Items.Single().TotalAmount.ShouldBe(111m);
        }

        [Fact]
        public async Task History_FiltersAndPagingStillComposeInsideTheWidenedSet()
        {
            // The set replaced ONE predicate. Everything the endpoint layered on top of it — status,
            // amount bounds, paging, ordering — has to keep composing with it and never across it.
            await GivenTheFleetAsync();
            await InsertPaymentAsync(NewPayment("A1-DONE", HostedA1, PaymentStatus.Completed, 100m));
            await InsertPaymentAsync(NewPayment("A2-DONE", HostedA2, PaymentStatus.Completed, 5000m));
            await InsertPaymentAsync(NewPayment("A1-FAIL", HostedA1, PaymentStatus.Failed, 100m));
            await InsertPaymentAsync(NewPayment("B1-DONE", HostedB1, PaymentStatus.Completed, 100m));

            await GivenTheCallerIsTheBoxAsync(HostA);

            var completed = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput { Status = PaymentStatus.Completed }));

            completed.TotalCount.ShouldBe(2);
            completed.Items.Select(i => i.Reference).OrderBy(r => r).ShouldBe(new[] { "A1-DONE", "A2-DONE" });

            var firstPage = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput { Status = PaymentStatus.Completed, MaxResultCount = 1 }));

            // TotalCount is the unpaged count OF THE BOX, not of the terminal and not of the table.
            firstPage.TotalCount.ShouldBe(2);
            firstPage.Items.Count.ShouldBe(1);

            var bounded = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(
                new GetPaymentHistoryInput { MinAmount = 1000m }));

            bounded.TotalCount.ShouldBe(1);
            bounded.Items.Single().Reference.ShouldBe("A2-DONE");
        }

        [Fact]
        public async Task DetachingAMerchant_RemovesItsRowsFromTheBoxsHistoryOnTheVeryNextRequest()
        {
            // The token is untouched throughout — this is the property "resolve at check" buys, applied
            // to reads. Detaching a merchant must close the box's view of its money immediately.
            await GivenTheFleetAsync();
            await InsertPaymentAsync(NewPayment("A1-ONE", HostedA1));
            await InsertPaymentAsync(NewPayment("A2-ONE", HostedA2));

            await GivenTheCallerIsTheBoxAsync(HostA);
            var before = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput()));
            before.Items.Select(i => i.Reference).OrderBy(r => r).ShouldBe(new[] { "A1-ONE", "A2-ONE" });

            await SoftDeleteTerminalAsync(HostedA2);

            await GivenTheCallerIsTheBoxAsync(HostA);
            var after = await WithUnitOfWorkAsync(() => CreateSut().GetPaymentHistoryAsync(new GetPaymentHistoryInput()));

            after.TotalCount.ShouldBe(1);
            after.Items.Single().Reference.ShouldBe("A1-ONE");
        }

        // =========================================================================================
        // The claim that GetPaymentByReferenceAsync needs no change of its own.
        // =========================================================================================

        [Fact]
        public async Task TheByReferenceReadScope_AlreadyContainsEveryIdTheHistoryScopeDoes()
        {
            // S8.1 asserts that the by-reference guard needs no edit because "the set simply got bigger".
            // That is only true if the E6/S6.4 caller scope is a SUPERSET of the box set — measured here
            // rather than assumed. If someone ever narrows one without the other, this goes red.
            await GivenTheFleetAsync();

            var box = await WithUnitOfWorkAsync(() => CreateResolver().ResolveBoxTerminalIdsAsync(HostA));

            var currentUser = Substitute.For<ICurrentUser>();
            currentUser.Roles.Returns(Array.Empty<string>());
            var principalAccessor = Substitute.For<ICurrentPrincipalAccessor>();
            principalAccessor.Principal.Returns(new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(POSClaimTypes.TerminalId, HostA.ToString()) }, "Test")));

            var callerScope = await WithUnitOfWorkAsync(() => new AccessibleActorScopeResolver(
                currentUser,
                principalAccessor,
                ServiceProvider.GetRequiredService<IActorAccessResolver>(),
                ServiceProvider.GetRequiredService<IActorHierarchyReadRepository>(),
                NullLogger<AccessibleActorScopeResolver>.Instance).ResolveForCurrentCallerAsync());

            callerScope.IsUnrestricted.ShouldBeFalse();
            foreach (var id in box)
            {
                callerScope.ActorIds.ShouldContain(id, $"the by-reference scope lost terminal {id}");
            }
        }

        // --- fixture --------------------------------------------------------------------------------

        /// <summary>
        /// Resolves the box with the REAL resolver and hands it to the app service through the harness
        /// substitute — the same wiring MultiMerchantScopeResolutionTests uses for the by-reference guard.
        /// </summary>
        private async Task GivenTheCallerIsTheBoxAsync(Guid terminalId)
        {
            GiveCallerTerminalClaim(terminalId);

            var box = await WithUnitOfWorkAsync(() => CreateResolver().ResolveBoxTerminalIdsAsync(terminalId));
            ScopeResolver.ResolveBoxTerminalIdsAsync(terminalId, Arg.Any<CancellationToken>()).Returns(box);
        }

        // The shared Terminals / PointsOfServices projections: excluded from Payment's migrations
        // (Payment does not own them), so the test host does not create them. Same post-S2.2 shape the
        // E6 scope tests use: nullable PdvId, self-referencing ParentTerminalId.

        private async Task GivenTheFleetAsync()
        {
            await CreateHierarchyTablesAsync();

            await InsertTerminalAsync(HostA, pdvId: null, parentTerminalId: null);
            await InsertTerminalAsync(HostB, pdvId: null, parentTerminalId: null);

            await InsertTerminalAsync(HostedA1, PdvActorId, HostA);
            await InsertTerminalAsync(HostedA2, PdvActorId, HostA);
            await InsertTerminalAsync(HostedB1, PdvActorId, HostB);

            await InsertTerminalAsync(Standalone, PdvActorId, parentTerminalId: null);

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

        private Task InsertTerminalAsync(Guid id, Guid? pdvId, Guid? parentTerminalId) =>
            WithUnitOfWorkAsync(async () =>
            {
                var db = await ServiceProvider.GetRequiredService<IDbContextProvider<PaymentDbContext>>().GetDbContextAsync();

                // GUIDs are BOUND, never inlined: Microsoft.Data.Sqlite writes them as UPPERCASE TEXT, so
                // a lowercase literal would never match the parameter EF binds when querying. The absent
                // ones become a literal NULL — ExecuteSqlRaw has no store mapping for DBNull, and NULL is
                // what the column actually holds for a Host.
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
                      VALUES (" + Bind(id) + "," + Bind(id) + "," + BindOrNull(pdvId) + ","
                        + Bind(OperatorActorId) + "," + BindOrNull(parentTerminalId) + ",0);";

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
