// ---------------------------------------------------------------------------------------------
// S1.2 / ADR-006 on the catalogue side.
//
// The Fatourati AquereurID is two things at once: the merchant Fatourati bills, and the first element of
// the (AquereurID, TypeCanal, ModeID) triplet that selects the MAC signing secret. While MerchantConfiguration
// took it straight off the query string, a terminal could make this service sign as any merchant that had a
// key row — and one terminal's impayés (Payment, derived) and catalogue (here, declared) could name two
// different merchants for the same request.
//
// These tests pin the derivation itself: terminalCode -> Terminal.PdvId -> PointsOfServices.ParentActorId ->
// Actors.Code, the declared value read only to be compared, and every way the chain can be broken refused
// for what it is rather than resolved to somebody's merchant.
//
// Production under test:
//   services/merchantconfiguration/.../Services/Authorization/OwningOperatorResolver.cs
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Grpc.InBound.Services;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.POSAuthentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.Fatourati
{
    public class OwningOperatorDerivationTests
    {
        private static readonly Guid PdvActorId = Guid.Parse("3a1e012d-1479-5386-704b-dd9a5f067fb9");
        private static readonly Guid OperatorActorId = Guid.Parse("3a20e082-416a-8bb6-4137-f6b27f029fe5");
        private const string TerminalId = "3a1e0131-116e-5afd-9a3c-eb57f4d82950";
        private const string DerivedOperatorCode = "789";

        // ----------------------------------------------------------------------------- the happy path

        [Fact]
        public async Task Resolves_TheOperatorThatOwnsTheTerminalsPdv()
        {
            var sut = NewResolver(out _, out _);

            var derived = await sut.ResolveAsync(NewTerminal(), declaredOperatorCode: DerivedOperatorCode, flow: "billers");

            derived.ShouldBe(DerivedOperatorCode);
        }

        [Fact]
        public async Task TheDeclaredOperatorCodeIsIgnored_EvenWhenItNamesAnotherMerchant()
        {
            // The whole point: a client value that disagrees must never be the one that signs. "987" is the
            // other seeded operator and it HAS key rows, so before this change it would have been used.
            var sut = NewResolver(out _, out _);

            var derived = await sut.ResolveAsync(NewTerminal(), declaredOperatorCode: "987", flow: "billers");

            derived.ShouldBe(DerivedOperatorCode);
            derived.ShouldNotBe("987");
        }

        [Fact]
        public async Task AnAbsentDeclaredOperatorCodeIsFine()
        {
            // billers' OperatorCode is optional on the contract; nothing about the derivation depends on it.
            var sut = NewResolver(out _, out _);

            (await sut.ResolveAsync(NewTerminal(), declaredOperatorCode: null, flow: "billers")).ShouldBe(DerivedOperatorCode);
            (await sut.ResolveAsync(NewTerminal(), declaredOperatorCode: "", flow: "billers")).ShouldBe(DerivedOperatorCode);
        }

        // ----------------------------------------------------------------------------- the mismatch switch

        [Fact]
        public async Task WithTheRejectFlagOn_AMismatchIsRefusedWithItsOwnCode()
        {
            var sut = NewResolver(out _, out _, rejectMismatch: true);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => sut.ResolveAsync(NewTerminal(), declaredOperatorCode: "987", flow: "bills"));

            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.OperatorCodeMismatch);
        }

        [Fact]
        public async Task WithTheRejectFlagOn_AnAgreeingCodeStillPasses()
        {
            // The flag decides whether a DISAGREEING caller is told, not whether the field is accepted.
            var sut = NewResolver(out _, out _, rejectMismatch: true);

            (await sut.ResolveAsync(NewTerminal(), declaredOperatorCode: DerivedOperatorCode, flow: "bills"))
                .ShouldBe(DerivedOperatorCode);
        }

        // ----------------------------------------------------------------------------- broken chains

        [Theory]
        [InlineData("")]                                       // a HOST box, or a mis-provisioned row
        [InlineData(null)]
        [InlineData("not-a-guid")]
        public async Task ATerminalWithNoUsablePdv_IsRefused_NotResolvedToSomebodysMerchant(string? pdvId)
        {
            var sut = NewResolver(out _, out _);
            var terminal = NewTerminal();
            terminal.PdvId = pdvId ?? string.Empty;

            var ex = await Should.ThrowAsync<BusinessException>(
                () => sut.ResolveAsync(terminal, DerivedOperatorCode, "billers"));

            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.PdvOwnerNotResolved);
        }

        [Fact]
        public async Task APdvThatNoLongerExists_IsRefused()
        {
            var sut = NewResolver(out var pdvRepo, out _);
            pdvRepo.GetByActorIdAsync(PdvActorId, Arg.Any<CancellationToken>()).Returns((PointsOfService?)null);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => sut.ResolveAsync(NewTerminal(), DerivedOperatorCode, "billers"));

            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.PdvOwnerNotResolved);
            ex.Data["Reason"].ShouldBe("PdvNotFound");
        }

        [Fact]
        public async Task APdvWithNoParentActor_IsRefused()
        {
            var sut = NewResolver(out var pdvRepo, out _);
            var orphan = NewPdv();
            orphan.ParentActorId = null;
            pdvRepo.GetByActorIdAsync(PdvActorId, Arg.Any<CancellationToken>()).Returns(orphan);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => sut.ResolveAsync(NewTerminal(), DerivedOperatorCode, "billers"));

            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.PdvOwnerNotResolved);
            ex.Data["Reason"].ShouldBe("NoParentActor");
        }

        [Fact]
        public async Task AParentActorWithNoCode_IsRefused()
        {
            var sut = NewResolver(out _, out var actorRepo);
            actorRepo.FindAsync(OperatorActorId, Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns((Actor?)null);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => sut.ResolveAsync(NewTerminal(), DerivedOperatorCode, "billers"));

            ex.Code.ShouldBe(MerchantConfigurationDomainErrorCodes.PdvOwnerNotResolved);
            ex.Data["Reason"].ShouldBe("OperatorActorNotFound");
        }

        // ----------------------------------------------------------------------------- HTTP contract

        [Fact]
        public void BothRefusals_Answer400_NotAbpsDefault403()
        {
            // Neither is an authorization verdict: one says the terminal's own row cannot name a merchant, the
            // other says the caller sent a code that disagrees with it. Same statuses Payment answers.
            var options = new AbpExceptionHttpStatusCodeOptions();
            MerchantConfigurationHttpStatusCodes.Apply(options);

            options.ErrorCodeToHttpStatusCodeMappings[MerchantConfigurationDomainErrorCodes.PdvOwnerNotResolved]
                .ShouldBe(HttpStatusCode.BadRequest);
            options.ErrorCodeToHttpStatusCodeMappings[MerchantConfigurationDomainErrorCodes.OperatorCodeMismatch]
                .ShouldBe(HttpStatusCode.BadRequest);
        }

        [Fact]
        public void TheRejectFlagKeepsPaymentsName_SoOneSettingMeansTheSameThingInBothServices()
        {
            OwningOperatorResolver.RejectMismatchConfigKey
                .ShouldEndWith("MultiMerchant:RejectDeprecatedOperatorCodeMismatch");
        }

        // ----------------------------------------------------------------------------- fixtures

        private static GetTerminalByCodeResponse NewTerminal() => new()
        {
            Id = TerminalId,
            PdvId = PdvActorId.ToString()
        };

        // Built through the EF constructor rather than the 17-argument public one: the resolver reads two
        // properties, and pinning this test to a provisioning signature it does not care about would make it
        // fail for reasons that are not about the derivation.
        private static PointsOfService NewPdv()
        {
            var pdv = (PointsOfService)Activator.CreateInstance(typeof(PointsOfService), nonPublic: true)!;
            pdv.ActorId = PdvActorId;
            pdv.ParentActorId = OperatorActorId;
            return pdv;
        }

        private static Actor NewOperatorActor(string code)
        {
            var actor = (Actor)Activator.CreateInstance(typeof(Actor), nonPublic: true)!;
            actor.Code = code;
            actor.Name = "DGSN 789";
            return actor;
        }

        private static OwningOperatorResolver NewResolver(
            out IPointsOfServiceRepository pdvRepo,
            out IActorRepository actorRepo,
            bool rejectMismatch = false)
        {
            pdvRepo = Substitute.For<IPointsOfServiceRepository>();
            pdvRepo.GetByActorIdAsync(PdvActorId, Arg.Any<CancellationToken>()).Returns(NewPdv());

            actorRepo = Substitute.For<IActorRepository>();
            actorRepo.FindAsync(OperatorActorId, Arg.Any<bool>(), Arg.Any<CancellationToken>())
                     .Returns(NewOperatorActor(DerivedOperatorCode));

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    [OwningOperatorResolver.RejectMismatchConfigKey] = rejectMismatch ? "true" : "false"
                })
                .Build();

            // POSAuthenticationService is a concrete, non-virtual gRPC wrapper — not substitutable, and
            // ResolveAsync never touches it (the caller hands in the terminal it already loaded). The
            // by-terminal-code path is exercised end to end by the integration collection instead.
            return new OwningOperatorResolver(
                posAuthenticationService: null!, pdvRepo, actorRepo, configuration,
                NullLogger<OwningOperatorResolver>.Instance);
        }
    }
}
