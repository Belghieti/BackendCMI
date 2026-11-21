using System;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Authorization;
using CMIBills.Payment.Services.Authorization;
using Microsoft.Extensions.Caching.Distributed;
using Moq;
using Shouldly;
using Volo.Abp.Caching;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Authorization
{
    /// <summary>
    /// Verifies the actor-hierarchy resolution (Terminal → PDV → Operator, nearest explicit wins),
    /// matching the payment-mode resolution walk, and exact per-actor cache invalidation.
    /// The distributed cache is mocked to always invoke the factory (cold cache) so the underlying
    /// repository walk is exercised.
    /// </summary>
    public class AuthRequirementResolverTests
    {
        private static readonly Guid Term = Guid.NewGuid();
        private static readonly Guid Pdv = Guid.NewGuid();
        private static readonly Guid Op = Guid.NewGuid();
        private const string Mode = PaymentModeCodes.EXTRACTIVE;

        private static Mock<IDistributedCache<AuthRequirementCacheItem>> ColdCache()
        {
            var cache = new Mock<IDistributedCache<AuthRequirementCacheItem>>();
            cache.Setup(c => c.GetOrAddAsync(
                    It.IsAny<string>(),
                    It.IsAny<Func<Task<AuthRequirementCacheItem>>>(),
                    It.IsAny<Func<DistributedCacheEntryOptions>>(),
                    It.IsAny<bool?>(),
                    It.IsAny<bool>(),
                    It.IsAny<CancellationToken>()))
                .Returns<string, Func<Task<AuthRequirementCacheItem>>, Func<DistributedCacheEntryOptions>, bool?, bool, CancellationToken>(
                    (key, factory, opt, hide, uow, ct) => factory());
            return cache;
        }

        private static AuthRequirementResolver Resolver(
            Mock<IActorPaymentModeRepository> repo, Mock<IDistributedCache<AuthRequirementCacheItem>> cache)
            => new(repo.Object, cache.Object);

        [Fact]
        public async Task TerminalExplicit_Wins_OverPdvAndOperator()
        {
            var repo = new Mock<IActorPaymentModeRepository>();
            repo.Setup(r => r.FindExplicitAuthRequirementAsync(Mode, Term)).ReturnsAsync(PaymentAuthRequirement.User);
            repo.Setup(r => r.FindExplicitAuthRequirementAsync(Mode, Pdv)).ReturnsAsync(PaymentAuthRequirement.Both);
            repo.Setup(r => r.FindExplicitAuthRequirementAsync(Mode, Op)).ReturnsAsync(PaymentAuthRequirement.None);

            var result = await Resolver(repo, ColdCache()).ResolveAsync(ActorType.Terminal, Term, Pdv, Op, Mode);

            result.ShouldBe(PaymentAuthRequirement.User);
        }

        [Fact]
        public async Task PdvWins_WhenTerminalUnset()
        {
            var repo = new Mock<IActorPaymentModeRepository>();
            repo.Setup(r => r.FindExplicitAuthRequirementAsync(Mode, Term)).ReturnsAsync((PaymentAuthRequirement?)null);
            repo.Setup(r => r.FindExplicitAuthRequirementAsync(Mode, Pdv)).ReturnsAsync(PaymentAuthRequirement.User);
            repo.Setup(r => r.FindExplicitAuthRequirementAsync(Mode, Op)).ReturnsAsync(PaymentAuthRequirement.Both);

            var result = await Resolver(repo, ColdCache()).ResolveAsync(ActorType.Terminal, Term, Pdv, Op, Mode);

            result.ShouldBe(PaymentAuthRequirement.User);
        }

        [Fact]
        public async Task OperatorFallback_WhenTerminalAndPdvUnset()
        {
            var repo = new Mock<IActorPaymentModeRepository>();
            repo.Setup(r => r.FindExplicitAuthRequirementAsync(Mode, It.IsAny<Guid>())).ReturnsAsync((PaymentAuthRequirement?)null);
            repo.Setup(r => r.FindExplicitAuthRequirementAsync(Mode, Op)).ReturnsAsync(PaymentAuthRequirement.Terminal);

            var result = await Resolver(repo, ColdCache()).ResolveAsync(ActorType.Terminal, Term, Pdv, Op, Mode);

            result.ShouldBe(PaymentAuthRequirement.Terminal);
        }

        [Fact]
        public async Task NothingConfigured_ReturnsNull()
        {
            var repo = new Mock<IActorPaymentModeRepository>();
            repo.Setup(r => r.FindExplicitAuthRequirementAsync(It.IsAny<string>(), It.IsAny<Guid>()))
                .ReturnsAsync((PaymentAuthRequirement?)null);

            var result = await Resolver(repo, ColdCache()).ResolveAsync(ActorType.Terminal, Term, Pdv, Op, Mode);

            result.ShouldBeNull();
        }

        [Fact]
        public async Task Invalidate_RemovesKeyForEveryKnownMode()
        {
            var repo = new Mock<IActorPaymentModeRepository>();
            var cache = ColdCache();

            await Resolver(repo, cache).InvalidateAsync(Pdv);

            foreach (var code in new[] { PaymentModeCodes.TPE_PUSH, PaymentModeCodes.EXTRACTIVE, PaymentModeCodes.DECLARATIVE })
            {
                cache.Verify(c => c.RemoveAsync($"{Pdv}:{code}",
                    It.IsAny<bool?>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
            }
        }
    }
}
