using System;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration;
using CMIBills.MerchantConfiguration.ActorMenuLines;
using CMIBills.MerchantConfiguration.Enums;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    /// <summary>
    /// Review A4 — a duplicate live (ActorId, MenuLineId) throws a friendly BusinessException with a
    /// domain error code (not a raw DbUpdateException / 500).
    /// </summary>
    public class ActorMenuLineManagerTests
    {
        [Fact]
        public async Task CreateAsync_throws_business_exception_on_duplicate_live_pair()
        {
            var repo = Substitute.For<IActorMenuLineRepository>();
            // A live row already exists for this actor + menu line (soft-delete filter is applied by
            // GetCountAsync, so this only reflects live rows).
            repo.GetCountAsync(
                    Arg.Any<string?>(), Arg.Any<Guid?>(), Arg.Any<int?>(), Arg.Any<bool?>(),
                    Arg.Any<ActorType?>(), Arg.Any<Guid?>(), Arg.Any<CancellationToken>())
                .Returns(1L);

            var manager = new ActorMenuLineManager(repo);

            var ex = await Should.ThrowAsync<BusinessException>(() =>
                manager.CreateAsync(Guid.NewGuid(), menuLineId: 1, isEnabled: true, actorType: ActorType.Terminal));

            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.DuplicateActorMenuLine);

            // And it must NOT attempt an insert when the duplicate is detected.
            await repo.DidNotReceive().InsertAsync(Arg.Any<ActorMenuLine>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
        }
    }
}
