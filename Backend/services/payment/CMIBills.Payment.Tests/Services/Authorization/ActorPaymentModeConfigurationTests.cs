// ---------------------------------------------------------------------------------------------
// The CONFIGURATION side of conditional auth — the endpoint that SETS AuthRequirement.
//
// The `null ≡ Both` work hardened the ENFORCEMENT side and shipped with 49 evaluator tests, while this
// path — the only way a backoffice puts a requirement on an (actor × mode) — had none. It answered 404
// for every create that carried an AuthRequirement: the Suite base inserts through the manager without
// `autoSave`, so the row is only a tracked Added entry, and the override then re-read it with
// `GetAsync(dto.Id)`, which is a QUERY (`includeDetails: true` → LINQ, not a change-tracker lookup) and
// cannot see a pending insert. EntityNotFoundException → 404, and the create rolled back with it.
//
// These tests run the real app service over the real EF/SQLite context inside a real unit of work, so
// they exercise exactly that interaction: anything that re-reads its own unsaved write fails here.
//
// Production under test:
//   services/payment/CMIBills.Payment/Services/ActorPaymentModes/ActorPaymentModesAppService.Extended.cs
// ---------------------------------------------------------------------------------------------

using System;
using System.Threading.Tasks;
using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp.Caching;
using Volo.Abp.DependencyInjection;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Authorization
{
    public class ActorPaymentModeConfigurationTests : PaymentIntegrationTestBase
    {
        private const int ExtractiveModeId = 2;

        /// <summary>
        /// The app service, constructed the way the rest of this suite constructs app services: real
        /// collaborators from the container, no DI interceptors (the HTTP-layer permission attributes are
        /// asserted elsewhere — what is under test here is the persistence interaction).
        /// </summary>
        private ActorPaymentModesAppService Sut()
        {
            var sut = new ActorPaymentModesAppService(
                ServiceProvider.GetRequiredService<IActorPaymentModeRepository>(),
                ServiceProvider.GetRequiredService<ActorPaymentModeManager>(),
                ServiceProvider.GetRequiredService<IDistributedCache<ActorPaymentModeDownloadTokenCacheItem, string>>());

            sut.LazyServiceProvider = ServiceProvider.GetRequiredService<IAbpLazyServiceProvider>();
            return sut;
        }

        private static ActorPaymentModeCreateDto NewCreateInput(Guid actorId, PaymentAuthRequirement? requirement) =>
            new()
            {
                ActorId = actorId,
                PaymentModeId = ExtractiveModeId,
                IsEnabled = true,
                ActorType = ActorType.PDV,
                AuthRequirement = requirement
            };

        private Task<ActorPaymentMode> ReadAsync(Guid id) =>
            WithUnitOfWorkAsync(() => ServiceProvider.GetRequiredService<IActorPaymentModeRepository>().GetAsync(id));

        // ----------------------------------------------------------------------------- create

        [Theory]
        [InlineData(PaymentAuthRequirement.None)]      // 0 — terminal only
        [InlineData(PaymentAuthRequirement.User)]      // 1 — terminal + operator
        [InlineData(PaymentAuthRequirement.Terminal)]  // 2 — the Terminal bit, kept for data compatibility
        [InlineData(PaymentAuthRequirement.Both)]      // 3
        public async Task Create_WithAnAuthRequirement_Persists_It(PaymentAuthRequirement requirement)
        {
            // THE regression: this threw EntityNotFoundException (HTTP 404) for every value, and the row
            // was rolled back — conditional auth could not be configured at creation time at all.
            var actorId = Guid.NewGuid();

            var dto = await WithUnitOfWorkAsync(() => Sut().CreateAsync(NewCreateInput(actorId, requirement)));

            dto.AuthRequirement.ShouldBe(requirement);

            var persisted = await ReadAsync(dto.Id);
            persisted.AuthRequirement.ShouldBe(requirement);
            persisted.ActorId.ShouldBe(actorId);
            persisted.PaymentModeId.ShouldBe(ExtractiveModeId);
            persisted.IsEnabled.ShouldBeTrue();
        }

        [Fact]
        public async Task Create_WithoutAnAuthRequirement_LeavesItUnconfigured()
        {
            // The control that always passed — the defect lived inside `if (input.AuthRequirement.HasValue)`.
            // Unconfigured is not "no auth": the evaluator reads null as Both (ADR: null ≡ Both).
            var dto = await WithUnitOfWorkAsync(() => Sut().CreateAsync(NewCreateInput(Guid.NewGuid(), requirement: null)));

            dto.AuthRequirement.ShouldBeNull();
            (await ReadAsync(dto.Id)).AuthRequirement.ShouldBeNull();
        }

        [Fact]
        public async Task Create_WritesExactlyOneRow_AndReturnsItsId()
        {
            var actorId = Guid.NewGuid();

            var dto = await WithUnitOfWorkAsync(() => Sut().CreateAsync(NewCreateInput(actorId, PaymentAuthRequirement.User)));

            dto.Id.ShouldNotBe(Guid.Empty);
            var rows = await WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<IActorPaymentModeRepository>().GetListAsync(x => x.ActorId == actorId));
            rows.Count.ShouldBe(1);
            rows[0].Id.ShouldBe(dto.Id);
        }

        // ----------------------------------------------------------------------------- update

        [Fact]
        public async Task Update_ChangesTheRequirement_AndPersistsIt()
        {
            var created = await WithUnitOfWorkAsync(() =>
                Sut().CreateAsync(NewCreateInput(Guid.NewGuid(), PaymentAuthRequirement.None)));

            var updated = await WithUnitOfWorkAsync(() => Sut().UpdateAsync(created.Id, new ActorPaymentModeUpdateDto
            {
                ActorId = created.ActorId,
                PaymentModeId = created.PaymentModeId,
                IsEnabled = created.IsEnabled,
                ActorType = created.ActorType,
                ActorTypeId = created.ActorTypeId,
                AuthRequirement = PaymentAuthRequirement.User,
                ConcurrencyStamp = created.ConcurrencyStamp
            }));

            updated.AuthRequirement.ShouldBe(PaymentAuthRequirement.User);
            (await ReadAsync(created.Id)).AuthRequirement.ShouldBe(PaymentAuthRequirement.User);
        }

        [Fact]
        public async Task Update_WithAnExplicitNull_ClearsTheRequirementBackToUnconfigured()
        {
            // The documented way back to "inherit / legacy" — and, since ADR null ≡ Both, the way to make a
            // pair require an operator again by clearing it. Must not be silently ignored.
            var created = await WithUnitOfWorkAsync(() =>
                Sut().CreateAsync(NewCreateInput(Guid.NewGuid(), PaymentAuthRequirement.None)));

            await WithUnitOfWorkAsync(() => Sut().UpdateAsync(created.Id, new ActorPaymentModeUpdateDto
            {
                ActorId = created.ActorId,
                PaymentModeId = created.PaymentModeId,
                IsEnabled = created.IsEnabled,
                ActorType = created.ActorType,
                ActorTypeId = created.ActorTypeId,
                AuthRequirement = null,
                ConcurrencyStamp = created.ConcurrencyStamp
            }));

            (await ReadAsync(created.Id)).AuthRequirement.ShouldBeNull();
        }

        // ----------------------------------------------------------------------------- round trip

        [Fact]
        public async Task CreateThenRead_IsWhatTheBackofficeDoes_AndItWorksInOneGo()
        {
            // The workaround this fix removes was "create bare, then PUT the requirement with the
            // concurrencyStamp". One call must be enough.
            var actorId = Guid.NewGuid();

            var dto = await WithUnitOfWorkAsync(() => Sut().CreateAsync(NewCreateInput(actorId, PaymentAuthRequirement.Both)));
            var readBack = await WithUnitOfWorkAsync(() => Sut().GetAsync(dto.Id));

            readBack.AuthRequirement.ShouldBe(PaymentAuthRequirement.Both);
            readBack.ActorId.ShouldBe(actorId);
        }
    }
}
