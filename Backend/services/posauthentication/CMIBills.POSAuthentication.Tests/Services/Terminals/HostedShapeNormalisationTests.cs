// ---------------------------------------------------------------------------------------------
//  S3.6 — ONE hosted shape, whichever road the row took to get there.
//
//  There are two ways to become Hosted: created hosted (S3.1), or created as a box of its own and
//  attached later (S3.6). The create path normalised the row; the attach path only re-parented it,
//  so an attached merchant kept its own serial, its own imprint, possibly IsSoftPos, its own
//  TerminalTypeId and — the one that matters — its own ntfy topic. That last one is silent: ADR-002
//  gives a box exactly ONE WebSocket, Epic 7 routes every push for a hosted merchant to the HOST's
//  topic, so a topic left behind on the merchant is a topic nothing subscribes to and messages that
//  vanish with no error anywhere.
//
//  These tests state the property the model rests on: the two roads end in the SAME state. They are
//  written against observable values — the row after the call and the notification service's table —
//  never against "was a method called".
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Terminals;
using Shouldly;
using Volo.Abp;
using Xunit;
using TerminalConfigChangedEto = CMIBills.POSAuthentication.Events.Etos.TerminalConfigChangedEto;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class HostedShapeNormalisationTests
    {
        private readonly TerminalCrudCharacterizationHarness _h = new();

        private static readonly Guid MerchantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid MerchantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        /// <summary>
        /// The whole finding in one test: a terminal that was a box of its own — hardware serial,
        /// hardware imprint, SoftPOS, its own terminal type, its own ntfy topic — gives every one of
        /// them up when it is put on someone else's box.
        /// </summary>
        [Fact]
        public async Task Attach_ATerminalThatWasABoxOfItsOwn_GivesUpEverythingThatBelongsToABox()
        {
            var host = _h.GivenHost();
            var candidate = GivenABoxOfItsOwn(out var topic);

            var serialBefore = candidate.SerialNumber;
            var imprintBefore = candidate.Imprint;
            var terminalTypeBefore = candidate.TerminalTypeId;

            // The premise: it really did start out as something else.
            serialBefore.ShouldNotBeNullOrWhiteSpace();
            imprintBefore.ShouldNotBeNullOrWhiteSpace();
            candidate.IsSoftPos.ShouldBeTrue();
            terminalTypeBefore.ShouldNotBe(host.TerminalTypeId);
            _h.HasNotificationTopic(candidate.ActorId).ShouldBeTrue();

            var dto = await _h.Sut.AttachHostedTerminalAsync(host.Id, candidate.Id);

            candidate.Role.ShouldBe(TerminalRole.Hosted);

            // No hardware identity: it describes no box.
            candidate.SerialNumber.ShouldBeEmpty();
            candidate.SerialNumber.ShouldNotBe(serialBefore);
            candidate.Imprint.ShouldBeEmpty();
            candidate.Imprint.ShouldNotBe(imprintBefore);

            // Never a SoftPOS: a hosted row neither authenticates nor binds a device.
            candidate.IsSoftPos.ShouldBeFalse();

            // Inherited, not kept.
            candidate.TerminalTypeId.ShouldBe(host.TerminalTypeId);
            candidate.TerminalTypeId.ShouldNotBe(terminalTypeBefore);

            // And the one that used to break quietly: NO settings row survives for the hosted row.
            _h.HasNotificationTopic(candidate.ActorId).ShouldBeFalse();
            _h.NotificationSettingsTable.Values.ShouldNotContain(row => row.UserId == candidate.ActorId.ToString());
            _h.DeletedNotificationSettingIds.ShouldHaveSingleItem().ShouldBe(topic.Id);

            // The answer the back office reads carries the normalised row, not the pre-attach one.
            dto.SerialNumber.ShouldBeEmpty();
            dto.Imprint.ShouldBeEmpty();
            dto.TerminalTypeId.ShouldBe(host.TerminalTypeId);
            dto.Role.ShouldBe(TerminalRole.Hosted);

            _h.PublishedEvents.OfType<TerminalConfigChangedEto>().ShouldHaveSingleItem()
                .TerminalId.ShouldBe(candidate.Id);
        }

        /// <summary>
        /// ADR-002 stated over the finished box rather than over one call: after the attach the box
        /// carries exactly one topic and it is the HOST's. The host's own registration is not touched
        /// on the way past.
        /// </summary>
        [Fact]
        public async Task Attach_LeavesTheBoxHoldingExactlyOneTopic_AndItIsTheHosts()
        {
            var host = _h.GivenHost();
            var hostTopic = _h.GivenNotificationTopic(host.ActorId);
            var candidate = GivenABoxOfItsOwn(out _);

            _h.NotificationSettingsTable.Count.ShouldBe(2);

            await _h.Sut.AttachHostedTerminalAsync(host.Id, candidate.Id);

            var survivor = _h.NotificationSettingsTable.Values.ShouldHaveSingleItem();
            survivor.Id.ShouldBe(hostTopic.Id);
            survivor.UserId.ShouldBe(host.ActorId.ToString());
            survivor.NtfyUri.ShouldBe(hostTopic.NtfyUri);
            survivor.IsActive.ShouldBeTrue();
        }

        /// <summary>
        /// The state-equivalence property the finding is really about: a merchant CREATED hosted and a
        /// merchant ATTACHED afterwards are the same thing on the same box. Asserted aspect by aspect
        /// against the created row, so the two paths cannot drift apart again without this failing.
        /// </summary>
        [Fact]
        public async Task AHostedRowThatWasAttached_IsIndistinguishableFromOneThatWasCreatedHosted()
        {
            var host = _h.GivenHost();

            var created = await CreateHostedAsync(host, MerchantA);
            var attached = GivenABoxOfItsOwn(out _, pdvId: MerchantB);

            await _h.Sut.AttachHostedTerminalAsync(host.Id, attached.Id);

            attached.Role.ShouldBe(created.Role);
            attached.SerialNumber.ShouldBe(created.SerialNumber);
            attached.Imprint.ShouldBe(created.Imprint);
            attached.IsSoftPos.ShouldBe(created.IsSoftPos);
            attached.TerminalTypeId.ShouldBe(created.TerminalTypeId);
            _h.HasNotificationTopic(attached.ActorId).ShouldBe(_h.HasNotificationTopic(created.ActorId));

            // ...and both of them are anchored to what the shape actually IS, so the test cannot pass
            // by having both paths be wrong in the same way.
            created.Role.ShouldBe(TerminalRole.Hosted);
            created.SerialNumber.ShouldBeEmpty();
            created.Imprint.ShouldBeEmpty();
            created.IsSoftPos.ShouldBeFalse();
            created.TerminalTypeId.ShouldBe(host.TerminalTypeId);
            _h.HasNotificationTopic(created.ActorId).ShouldBeFalse();
        }

        /// <summary>
        /// Removal is idempotent: a row that never had a topic — one created hosted, or one already
        /// normalised by an earlier attach — attaches with no complaint and nothing is deleted.
        /// </summary>
        [Fact]
        public async Task Attach_ATerminalWithNoTopicOfItsOwn_Succeeds()
        {
            var host = _h.GivenHost();
            var candidate = _h.GivenTerminal(
                externalTerminalId: "TRM-NO-TOPIC", serialNumber: string.Empty, pdvId: MerchantA);

            _h.HasNotificationTopic(candidate.ActorId).ShouldBeFalse();

            await Should.NotThrowAsync(_h.Sut.AttachHostedTerminalAsync(host.Id, candidate.Id));

            candidate.ParentTerminalId.ShouldBe(host.Id);
            _h.DeletedNotificationSettingIds.ShouldBeEmpty();
        }

        /// <summary>
        /// If the topic cannot be given up the attach is REFUSED, and the terminal is left exactly as
        /// it was. A box that silently ends up holding two topics is worse than an attach that has to
        /// be retried, and there is no half-way state to clean up: nothing is written.
        /// </summary>
        [Fact]
        public async Task Attach_WhenTheTopicCannotBeRemoved_IsRefusedAndNothingIsChanged()
        {
            var host = _h.GivenHost();
            var candidate = GivenABoxOfItsOwn(out var topic);
            _h.GivenNotificationTopicRemovalFails();

            var serialBefore = candidate.SerialNumber;
            var imprintBefore = candidate.Imprint;
            var terminalTypeBefore = candidate.TerminalTypeId;

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.AttachHostedTerminalAsync(host.Id, candidate.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:HostedTopicRemovalFailed");
            ex.Data["ActorId"].ShouldBe(candidate.ActorId);

            candidate.ParentTerminalId.ShouldBeNull();
            candidate.Role.ShouldBe(TerminalRole.Standalone);
            candidate.SerialNumber.ShouldBe(serialBefore);
            candidate.Imprint.ShouldBe(imprintBefore);
            candidate.IsSoftPos.ShouldBeTrue();
            candidate.TerminalTypeId.ShouldBe(terminalTypeBefore);

            _h.HasNotificationTopic(candidate.ActorId).ShouldBeTrue();
            _h.NotificationSettingsTable[candidate.ActorId.ToString()].Id.ShouldBe(topic.Id);

            _h.Updated.ShouldBeEmpty();
            _h.PublishedEvents.ShouldBeEmpty();
        }

        /// <summary>
        /// Same refusal when the notification service cannot even be asked. "I do not know whether it
        /// owns a topic" is not "it owns none".
        /// </summary>
        [Fact]
        public async Task Attach_WhenTheNotificationServiceIsUnreachable_IsRefused()
        {
            var host = _h.GivenHost();
            var candidate = GivenABoxOfItsOwn(out _);
            _h.GivenNotificationTopicLookupIsUnavailable();

            var ex = await Should.ThrowAsync<BusinessException>(
                _h.Sut.AttachHostedTerminalAsync(host.Id, candidate.Id));

            ex.Code.ShouldBe("POSAuth:Terminal:HostedTopicRemovalFailed");
            candidate.ParentTerminalId.ShouldBeNull();
            _h.Updated.ShouldBeEmpty();
        }

        /// <summary>
        /// Detach does not hand the topic back. The row becomes Standalone with no serial and no topic,
        /// which is the state S3.6 already describes: visible, re-homeable, and unable to authenticate
        /// until it is put on a box again. Pinned here because "attach removes it" would otherwise be
        /// half a story.
        /// </summary>
        [Fact]
        public async Task Detach_DoesNotGiveTheTopicBack()
        {
            var host = _h.GivenHost();
            var candidate = GivenABoxOfItsOwn(out _);

            await _h.Sut.AttachHostedTerminalAsync(host.Id, candidate.Id);
            await _h.Sut.DetachHostedTerminalAsync(host.Id, candidate.Id);

            candidate.Role.ShouldBe(TerminalRole.Standalone);
            _h.HasNotificationTopic(candidate.ActorId).ShouldBeFalse();
            _h.AllNotificationSettings.ShouldBeEmpty();
        }

        // ----------------------------------------------------------------------------- fixtures

        /// <summary>
        /// A terminal provisioned as a box of its own: hardware serial, hardware imprint, SoftPOS, a
        /// terminal type that is not the host's, and its own ntfy topic. Every one of those is a thing
        /// only a box may own.
        /// </summary>
        private Terminal GivenABoxOfItsOwn(
            out TerminalCrudCharacterizationHarness.UserNotificationSettingsRow topic,
            Guid? pdvId = null)
        {
            var candidate = _h.GivenTerminal(
                externalTerminalId: "TRM-WAS-A-BOX",
                serialNumber: "SN-WAS-A-BOX",
                isSoftPos: true,
                actorId: Guid.NewGuid(),
                pdvId: pdvId ?? MerchantA,
                imprint: "IMPRINT-WAS-A-BOX");

            topic = _h.GivenNotificationTopic(candidate.ActorId);
            return candidate;
        }

        /// <summary>A merchant provisioned the other way: created hosted from the start.</summary>
        private async Task<Terminal> CreateHostedAsync(Terminal host, Guid pdvId)
        {
            _h.ActorReturnedByCreate = TerminalCrudCharacterizationHarness.NewActor(
                Guid.NewGuid(), "created hosted", "TRM-CREATED", "desc", isActive: true);

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-CREATED-HOSTED", serialNumber: null);
            input.Role = TerminalRole.Hosted;
            input.PdvId = pdvId;
            input.ParentTerminalId = host.Id;
            input.TerminalTypeId = Guid.NewGuid();

            await _h.Sut.CreateWithActorAsync(input);

            return _h.Inserted[^1];
        }
    }
}
