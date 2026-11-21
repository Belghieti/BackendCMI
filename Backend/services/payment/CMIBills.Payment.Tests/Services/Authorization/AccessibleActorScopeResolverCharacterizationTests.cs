// ---------------------------------------------------------------------------------------------
// S0.5 — CHARACTERIZATION of the actor scope the by-reference payment read is gated on:
// AccessibleActorScopeResolver -> ActorAccessResolver -> ActorHierarchyReadRepository
// (Services/Authorization/AccessibleActorScopeResolver.cs, ActorAccessResolver.cs,
//  Data/Authorization/ActorHierarchyReadRepository.cs).
//
// These tests describe the behaviour of the CURRENT code and are expected to be GREEN. A failure
// means either a real regression or a deliberate change that must be reviewed and re-recorded here.
//
// Two facts this file exists to pin:
//  (1) the resolver reads terminal_id off the ClaimsPrincipal (ICurrentPrincipalAccessor), which is a
//      DIFFERENT read path from the _currentUser.FindClaim("terminal_id") used by
//      GetPaymentHistoryAsync / RetrieveLastBillFatouratiAsync / GetPaymentDetailsAsync; and
//  (2) an unrecognised terminal id still yields a scope containing ITSELF, which is exactly why the
//      by-reference read keeps working in situations where history goes silently empty.
//
// The "Terminals" / "PointsOfServices" tables are read-only projections over tables Payment does not
// own; they are mapped with SetIsTableExcludedFromMigrations(true), so the test host's
// IRelationalDatabaseCreator.CreateTables() does NOT create them. They are created here with raw SQL.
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
using CMIBills.Payment.Services.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Authorization
{
    public class AccessibleActorScopeResolverCharacterizationTests : PaymentIntegrationTestBase
    {
        private static readonly Guid TerminalRowId = Guid.Parse("c0000000-0000-0000-0000-000000000001");
        private static readonly Guid TerminalActorId = Guid.Parse("c0000000-0000-0000-0000-000000000002");
        private static readonly Guid PdvActorId = Guid.Parse("c0000000-0000-0000-0000-000000000003");
        private static readonly Guid OperatorActorId = Guid.Parse("c0000000-0000-0000-0000-000000000004");
        private static readonly Guid UnknownActorId = Guid.Parse("c0000000-0000-0000-0000-0000000000ff");

        private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
        private readonly ICurrentPrincipalAccessor _principalAccessor = Substitute.For<ICurrentPrincipalAccessor>();

        private AccessibleActorScopeResolver CreateResolver() => new(
            _currentUser,
            _principalAccessor,
            ServiceProvider.GetRequiredService<IActorAccessResolver>(),
            ServiceProvider.GetRequiredService<IActorHierarchyReadRepository>(),
            NullLogger<AccessibleActorScopeResolver>.Instance);

        private void GivenPrincipalTerminalClaim(string? terminalId)
        {
            var claims = new List<Claim>();
            if (terminalId != null)
            {
                claims.Add(new Claim(POSClaimTypes.TerminalId, terminalId));
            }

            _principalAccessor.Principal.Returns(new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")));
        }

        [Fact]
        public async Task Characterization_ScopeResolver_SuperAdminRole_IsUnrestricted()
        {
            _currentUser.Roles.Returns(new[] { "admin" });
            GivenPrincipalTerminalClaim(null);

            var scope = await CreateResolver().ResolveForCurrentCallerAsync();

            scope.IsUnrestricted.ShouldBeTrue();
            scope.ActorIds.ShouldBeEmpty();
        }

        [Fact]
        public async Task Characterization_ScopeResolver_ReadAcrossRoleCmiuser_IsUnrestricted()
        {
            _currentUser.Roles.Returns(new[] { "cmiuser" });
            GivenPrincipalTerminalClaim(null);

            var scope = await CreateResolver().ResolveForCurrentCallerAsync();

            scope.IsUnrestricted.ShouldBeTrue();
        }

        [Fact]
        public async Task Characterization_ScopeResolver_NoTerminalClaimAndNoAnchors_IsEmptyDenyAll()
        {
            _currentUser.Roles.Returns(Array.Empty<string>());
            GivenPrincipalTerminalClaim(null);

            var scope = await CreateResolver().ResolveForCurrentCallerAsync();

            scope.IsUnrestricted.ShouldBeFalse();
            scope.ActorIds.ShouldBeEmpty();
            scope.IsEmpty.ShouldBeTrue();
        }

        [Fact]
        public async Task Characterization_ScopeResolver_UnknownTerminalClaim_StillYieldsAScopeContainingItself()
        {
            await CreateHierarchyTablesAsync();
            _currentUser.Roles.Returns(Array.Empty<string>());
            GivenPrincipalTerminalClaim(UnknownActorId.ToString());

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());

            // No Terminals row, no PointsOfServices row -> ActorAccessResolver's "operator/root" fallback
            // returns { actorId }. The scope is NOT Empty, which is why a by-reference read for a payment
            // carrying that terminal id STILL succeeds while GetPaymentHistoryAsync would go empty.
            scope.IsUnrestricted.ShouldBeFalse();
            scope.IsEmpty.ShouldBeFalse();
            scope.ActorIds.ShouldBe(new[] { UnknownActorId });
        }

        [Fact]
        public async Task Characterization_ScopeResolver_ResolvedTerminalChainIsKeyedOnTerminalsActorIdNotOnTheQueriedId()
        {
            await CreateHierarchyTablesAsync();
            // Deliberately break the documented invariant Terminals.Id == Terminals.ActorId so the test
            // shows WHICH column the chain is built from.
            await InsertTerminalRowAsync(TerminalRowId, TerminalActorId, PdvActorId, OperatorActorId, isDeleted: false);

            _currentUser.Roles.Returns(Array.Empty<string>());
            GivenPrincipalTerminalClaim(TerminalRowId.ToString());

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());

            // The row is FOUND by Id, but the chain is projected from ActorId / PdvId / ParentActorId.
            // The queried id (TerminalRowId) is NOT in the resulting set — so a payment whose TerminalId
            // equals the queried id would be refused once the invariant no longer holds.
            scope.ActorIds.OrderBy(g => g)
                .ShouldBe(new[] { TerminalActorId, PdvActorId, OperatorActorId }.OrderBy(g => g));
            scope.ActorIds.ShouldNotContain(TerminalRowId);
        }

        [Fact]
        public async Task Characterization_ScopeResolver_WithTheInvariantHolding_TheTerminalItselfIsInScope()
        {
            await CreateHierarchyTablesAsync();
            // The invariant the production comment relies on: Terminals.Id == the terminal's actor id.
            await InsertTerminalRowAsync(TerminalActorId, TerminalActorId, PdvActorId, OperatorActorId, isDeleted: false);

            _currentUser.Roles.Returns(Array.Empty<string>());
            GivenPrincipalTerminalClaim(TerminalActorId.ToString());

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());

            scope.ActorIds.ShouldContain(TerminalActorId);
            scope.ActorIds.ShouldContain(PdvActorId);
            scope.ActorIds.ShouldContain(OperatorActorId);
        }

        [Fact]
        public async Task Characterization_ScopeResolver_SoftDeletedTerminalRow_FallsBackToTheSelfOnlyChain()
        {
            await CreateHierarchyTablesAsync();
            await InsertTerminalRowAsync(TerminalActorId, TerminalActorId, PdvActorId, OperatorActorId, isDeleted: true);

            _currentUser.Roles.Returns(Array.Empty<string>());
            GivenPrincipalTerminalClaim(TerminalActorId.ToString());

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());

            // GetTerminalHierarchyAsync filters !IsDeleted, so the row is invisible and the resolver
            // takes the same "unrecognised -> itself" fallback as a completely unknown id.
            scope.ActorIds.ShouldBe(new[] { TerminalActorId });
        }

        [Fact]
        public async Task Characterization_ScopeResolver_ReadsTheTerminalClaimFromThePrincipalNotFromICurrentUser()
        {
            await CreateHierarchyTablesAsync();
            await InsertTerminalRowAsync(TerminalActorId, TerminalActorId, PdvActorId, OperatorActorId, isDeleted: false);

            _currentUser.Roles.Returns(Array.Empty<string>());
            // ICurrentUser knows the terminal...
            _currentUser.FindClaim(POSClaimTypes.TerminalId)
                .Returns(new Claim(POSClaimTypes.TerminalId, TerminalActorId.ToString()));
            // ...but the ClaimsPrincipal does not.
            GivenPrincipalTerminalClaim(null);

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());

            // Deny-all: the resolver never looks at ICurrentUser for the terminal. A test (or a caller)
            // that only populates ICurrentUser gets an empty scope from this resolver, and vice versa.
            scope.IsEmpty.ShouldBeTrue();
            _currentUser.DidNotReceive().FindClaim(POSClaimTypes.TerminalId);
        }

        [Fact]
        public async Task Characterization_ScopeResolver_UnparseableTerminalClaim_FallsThroughToTheAnchorBranch()
        {
            await CreateHierarchyTablesAsync();
            _currentUser.Roles.Returns(Array.Empty<string>());
            GivenPrincipalTerminalClaim("not-a-guid");

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());

            // Guid.TryParse fails -> the terminal branch is skipped entirely and, with no anchors, the
            // caller ends up with the empty (deny-all) scope.
            scope.IsEmpty.ShouldBeTrue();
        }

        [Fact]
        public async Task Characterization_ScopeResolver_OperatorAnchor_ExpandsToItsPdvsAndTerminals()
        {
            await CreateHierarchyTablesAsync();
            await InsertTerminalRowAsync(TerminalActorId, TerminalActorId, PdvActorId, OperatorActorId, isDeleted: false);
            await InsertPdvRowAsync(PdvActorId, OperatorActorId);

            _currentUser.Roles.Returns(Array.Empty<string>());
            GivenPrincipalTerminalClaim(null);
            // ICurrentUser.FindClaimValue is an EXTENSION over FindClaim, so the claims are stubbed here.
            _currentUser.FindClaim(CallerActorClaims.AssignedActorTypeClaim)
                .Returns(new Claim(CallerActorClaims.AssignedActorTypeClaim, "operator"));
            _currentUser.FindClaim(CallerActorClaims.OperatorsClaim)
                .Returns(new Claim(CallerActorClaims.OperatorsClaim, OperatorActorId.ToString()));

            var scope = await WithUnitOfWorkAsync(() => CreateResolver().ResolveForCurrentCallerAsync());

            // Anchor itself + child PDVs (ParentActorId == anchor) + terminals whose chain contains it.
            scope.IsUnrestricted.ShouldBeFalse();
            scope.ActorIds.OrderBy(g => g)
                .ShouldBe(new[] { OperatorActorId, PdvActorId, TerminalActorId }.OrderBy(g => g));
        }

        // --- raw-SQL creation of the two shared, migration-excluded projections --------------------

        private Task CreateHierarchyTablesAsync() => WithUnitOfWorkAsync(async () =>
        {
            var db = await ServiceProvider.GetRequiredService<IDbContextProvider<PaymentDbContext>>().GetDbContextAsync();
            await db.Database.ExecuteSqlRawAsync(
                // SCHEMA FIXTURE, updated by Epic 6 — assertions unchanged. S2.2 widened "PdvId" to NULL
                // and added the self-referencing "ParentTerminalId"; the projection now reads both, so a
                // fixture that hand-creates the physical table has to create the real one or every query
                // through it fails on a missing column. Every row inserted below still leaves
                // ParentTerminalId NULL, i.e. Standalone, so the recorded scopes are exactly as recorded.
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

        private Task InsertTerminalRowAsync(Guid id, Guid actorId, Guid pdvId, Guid parentActorId, bool isDeleted) =>
            WithUnitOfWorkAsync(async () =>
            {
                var db = await ServiceProvider.GetRequiredService<IDbContextProvider<PaymentDbContext>>().GetDbContextAsync();
                await db.Database.ExecuteSqlRawAsync(
                    @"INSERT INTO ""Terminals"" (""Id"",""ActorId"",""PdvId"",""ParentActorId"",""IsDeleted"")
                      VALUES ({0},{1},{2},{3},{4});",
                    // Bind the GUIDs as GUIDs: Microsoft.Data.Sqlite writes them as UPPERCASE TEXT, so a
                    // lowercase string literal would never match the parameter EF binds when querying.
                    id, actorId, pdvId, parentActorId, isDeleted);
            });

        private Task InsertPdvRowAsync(Guid actorId, Guid parentActorId) =>
            WithUnitOfWorkAsync(async () =>
            {
                var db = await ServiceProvider.GetRequiredService<IDbContextProvider<PaymentDbContext>>().GetDbContextAsync();
                await db.Database.ExecuteSqlRawAsync(
                    @"INSERT INTO ""PointsOfServices"" (""ActorId"",""ParentActorId"") VALUES ({0},{1});",
                    actorId, parentActorId);
            });
    }
}
