// ---------------------------------------------------------------------------------------------
//  D2 - initiate-auth / complete-auth fail OPEN on an unresolvable companion Actor.
//
//  THE DECISION, and it is deliberate: fail-open is KEPT. MerchantConfiguration owns Actor.IsActive,
//  every caller reaches it over gRPC, and making the check fail closed would turn any MC outage - a
//  restart, a partition, a bad deploy of a different service - into a total field outage in which
//  not one terminal in the country could authenticate or take a payment. That trades a narrow risk
//  the operator can also handle physically (a decommissioned box, whose sessions can be revoked
//  directly) for a fleet-wide availability failure on the system money moves through. E4 made that
//  call on purpose and this change does not reverse it.
//
//  WHAT WAS ACTUALLY BROKEN was narrower than "it fails open", and it is what these tests pin. The
//  old shape was `disabled = actor != null && !actor.IsActive` inside a try whose catch logged a
//  warning. The TRANSPORT failure was therefore observable - but the actor == null case, which is
//  MerchantConfiguration answering "I have no such actor" and is exactly what a mis-provisioned or
//  half-deleted terminal looks like, skipped the control and left NO trace anywhere at all. A
//  security control that silently does not run is indistinguishable from one that ran and passed.
//
//  So: same decision, one warning-level security event on BOTH unresolved branches, carrying a
//  stable event name so it can be alerted on and counted.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Authentication;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.POSAuthentication.Tests.TestSupport;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Authentication
{
    public class CompanionActorGateTests : TpeAuthenticationCharacterizationTestBase
    {
        private static AuthenticationInitiationRequestDto InitiateRequest(string imprint, string publicKey)
            => new()
            {
                HardwareImprint = imprint,
                ChallengeType = "RSA_SIGNATURE",
                PublicKey = publicKey,
                RequestTimestamp = FrozenNow
            };

        // ============================================================= the gate's three answers

        [Fact]
        public async Task AnActiveActor_ResolvesEnabled_AndSaysNothing()
        {
            var recorder = new RecordingLogger();
            var terminal = MakeTerminal();

            var status = await CompanionActorGate.ResolveAsync(
                MerchantConfigWithActor(true), terminal, recorder, stage: "unit");

            status.ShouldBe(CompanionActorStatus.Enabled);
            recorder.Warnings.ShouldBeEmpty();
        }

        [Fact]
        public async Task ADisabledActor_ResolvesDisabled_AndSaysNothingAboutASkippedCheck()
        {
            var recorder = new RecordingLogger();
            var terminal = MakeTerminal();

            var status = await CompanionActorGate.ResolveAsync(
                MerchantConfigWithActor(false), terminal, recorder, stage: "unit");

            // The check RAN and refused - the caller reports that in its own words, and this is not a
            // skipped-control event.
            status.ShouldBe(CompanionActorStatus.Disabled);
            recorder.Warnings.ShouldNotContain(w => w.Message.Contains(CompanionActorGate.CheckSkippedEvent));
        }

        /// <summary>
        /// The branch that was silent. MerchantConfiguration answers "no such actor" - no exception,
        /// nothing to catch - and the control does not run.
        /// </summary>
        [Fact]
        public async Task AnActorThatCannotBeFound_ResolvesUnresolved_AndRaisesTheSkippedCheckEvent()
        {
            var recorder = new RecordingLogger();
            var terminal = MakeTerminal();

            var status = await CompanionActorGate.ResolveAsync(
                MerchantConfigWithActor(null), terminal, recorder, stage: "unit");

            status.ShouldBe(CompanionActorStatus.Unresolved);

            var warning = recorder.Warnings
                .ShouldHaveSingleItem();

            warning.Message.ShouldContain(CompanionActorGate.CheckSkippedEvent);

            // It names the terminal, which is the whole point: an event nobody can trace to a box is
            // not observability.
            warning.Message.ShouldContain(terminal.Id.ToString());
            warning.Message.ShouldContain(terminal.ExternalTerminalId);
            warning.Message.ShouldContain(terminal.ActorId.ToString());

            // ...and it says the request was allowed to continue anyway.
            warning.Message.ShouldContain("FAILING OPEN");
        }

        /// <summary>The transport failure takes the same branch, and carries the exception with it.</summary>
        [Fact]
        public async Task AnUnreachableMerchantConfig_ResolvesUnresolved_AndRaisesTheSameEventWithTheException()
        {
            var recorder = new RecordingLogger();
            var terminal = MakeTerminal();

            var status = await CompanionActorGate.ResolveAsync(
                MerchantConfigUnreachable(), terminal, recorder, stage: "unit");

            status.ShouldBe(CompanionActorStatus.Unresolved);

            var warning = recorder.Warnings.ShouldHaveSingleItem();
            warning.Message.ShouldContain(CompanionActorGate.CheckSkippedEvent);
            warning.Message.ShouldContain(terminal.Id.ToString());
            warning.Exception.ShouldNotBeNull();
        }

        /// <summary>
        /// The gate never throws. It is called from three flows that each decide for themselves what
        /// an unresolved Actor means, and one of them (complete-auth) would fold a throw into an
        /// opaque Success=false - turning fail-open into fail-closed by accident.
        /// </summary>
        [Fact]
        public async Task TheGateNeverThrows_WhateverMerchantConfigDoes()
        {
            var recorder = new RecordingLogger();

            var status = await CompanionActorGate.ResolveAsync(
                merchantConfigService: null!, MakeTerminal(), recorder, stage: "unit");

            status.ShouldBe(CompanionActorStatus.Unresolved);
        }

        // ================================================= the two legs D2 names, end to end

        /// <summary>
        /// initiate-auth: the challenge is still issued (fail-open kept) AND the skipped control is
        /// now on the record. Before this change this request produced a challenge and not one line
        /// of evidence that the disabled-terminal check had been bypassed.
        /// </summary>
        [Fact]
        public async Task InitiateAuth_WithAnUnresolvableActor_StillIssuesAChallenge_ButRecordsTheSkippedCheck()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();

            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(null));

            var result = await sut.InitiateAuthenticationAsync(
                terminal.Id, InitiateRequest(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            // Fail-open, unchanged.
            result.ChallengeData.ShouldNotBeNullOrWhiteSpace();

            // ...and loud.
            var warning = Logs.Warnings
                .SingleOrDefault(w => w.Message.Contains(CompanionActorGate.CheckSkippedEvent))
                .ShouldNotBeNull("initiate-auth skipped the terminal-enabled check without recording it");

            warning.Message.ShouldContain("initiate-auth");
            warning.Message.ShouldContain(terminal.Id.ToString());
        }

        /// <summary>
        /// complete-auth runs the check a second time, because the terminal can be disabled between
        /// the two calls. It is the leg that actually mints the token, so a silently skipped control
        /// here is the more expensive of the two.
        /// </summary>
        [Fact]
        public async Task CompleteAuth_WithAnUnresolvableActor_RecordsTheSkippedCheck()
        {
            var crypto = RealCrypto();
            var terminal = MakeTerminal(publicKey: "not-a-real-key");
            GivenTerminal(terminal);

            var challenge = MakeChallenge(terminal.Id, "challenge-data");
            GivenChallenge(challenge);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(null));

            // The signature will not verify - that is fine and beside the point. What matters is that
            // the request got PAST the enabled check, and that getting past it left a record.
            await sut.CompleteAuthenticationAsync(terminal.Id, new AuthenticationCompletionRequestDto
            {
                ChallengeId = challenge.Id,
                Signature = "not-a-real-signature",
                ResponseTimestamp = FrozenNow,
                ProtocolVersion = "1.0"
            });

            var warning = Logs.Warnings
                .SingleOrDefault(w => w.Message.Contains(CompanionActorGate.CheckSkippedEvent))
                .ShouldNotBeNull("complete-auth skipped the terminal-enabled check without recording it");

            warning.Message.ShouldContain("complete-auth");
            warning.Message.ShouldContain(terminal.Id.ToString());
        }

        /// <summary>
        /// The negative half, and the one that keeps the event meaningful: a healthy resolution says
        /// nothing. An event that fires on every login is an event nobody can alert on.
        /// </summary>
        [Fact]
        public async Task InitiateAuth_WithAHealthyActor_RecordsNoSkippedCheck()
        {
            var crypto = RealCrypto();
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportSubjectPublicKeyInfoPem();

            var terminal = MakeTerminal(publicKey: pem);
            GivenTerminal(terminal);

            var sut = BuildSut(crypto, Substitute.For<ISessionTokenService>(), MerchantConfigWithActor(true));

            await sut.InitiateAuthenticationAsync(
                terminal.Id, InitiateRequest(crypto.GenerateHardwareImprint(Serial, Mac), pem));

            Logs.Entries.ShouldNotContain(e => e.Message.Contains(CompanionActorGate.CheckSkippedEvent));
        }
    }
}
