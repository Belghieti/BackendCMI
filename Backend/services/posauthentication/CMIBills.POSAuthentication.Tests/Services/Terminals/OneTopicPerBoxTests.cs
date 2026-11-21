// ---------------------------------------------------------------------------------------------
//  EPIC 7 / S7.3, from the provisioning side — ADR-002, "one ntfy topic per box".
//
//  The TPE holds exactly ONE WebSocket. Epic 7 routes every push for a hosted merchant to the host's
//  topic and puts the merchant in the payload; that only works if the merchants never got topics of
//  their own. S3.5 implemented the skip. This file states the invariant Epic 7 actually depends on,
//  which is a property of the WHOLE BOX rather than of one create call:
//
//      a box carrying N merchants holds exactly ONE topic, and it is the box's.
//
//  Worth its own test because the failure is silent in both directions. A topic registered for a
//  hosted row is a topic nothing subscribes to — messages vanish with no error anywhere. A box that
//  registered none receives nothing at all.
// ---------------------------------------------------------------------------------------------

using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Terminals;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class OneTopicPerBoxTests
    {
        private readonly TerminalCrudCharacterizationHarness _h = new();

        private static readonly Guid MerchantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private static readonly Guid MerchantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        [Fact]
        public async Task ABoxCarryingTwoMerchants_HoldsExactlyOneTopic_AndItIsTheBoxs()
        {
            var box = await CreateAsync(role: TerminalRole.Host, serialNumber: "SN-BOX-1", externalTerminalId: null);

            var merchantOne = await CreateAsync(
                role: TerminalRole.Hosted, externalTerminalId: "TRM-M1", serialNumber: null,
                pdvId: MerchantA, parentTerminalId: box.Id);
            var merchantTwo = await CreateAsync(
                role: TerminalRole.Hosted, externalTerminalId: "TRM-M2", serialNumber: null,
                pdvId: MerchantB, parentTerminalId: box.Id);

            // Three terminals provisioned, one topic.
            _h.Inserted.Count.ShouldBe(3);
            var topic = _h.AllNotificationSettings.ShouldHaveSingleItem();

            topic.UserId.ShouldBe(box.ActorId.ToString());
            topic.IsActive.ShouldBeTrue();

            // ...and it is not either merchant's, which is the way this can go wrong quietly.
            topic.UserId.ShouldNotBe(merchantOne.ActorId.ToString());
            topic.UserId.ShouldNotBe(merchantTwo.ActorId.ToString());
        }

        [Fact]
        public async Task AStandaloneTerminal_StillHoldsItsOwnTopic()
        {
            // The control: the entire fleet today. A standalone terminal IS its box.
            var terminal = await CreateAsync(
                role: TerminalRole.Standalone, externalTerminalId: "TRM-STD",
                serialNumber: "SN-STD", pdvId: MerchantA);

            _h.AllNotificationSettings.ShouldHaveSingleItem().UserId.ShouldBe(terminal.ActorId.ToString());
        }

        [Fact]
        public async Task EveryTopicEverRegistered_BelongsToATerminalThatIsNotHosted()
        {
            var box = await CreateAsync(role: TerminalRole.Host, serialNumber: "SN-BOX-2", externalTerminalId: null);
            await CreateAsync(role: TerminalRole.Hosted, externalTerminalId: "TRM-M3", serialNumber: null,
                pdvId: MerchantA, parentTerminalId: box.Id);
            await CreateAsync(role: TerminalRole.Standalone, externalTerminalId: "TRM-STD2", serialNumber: "SN-STD2",
                pdvId: MerchantB);

            // Stated as a property over the whole fleet rather than per call, so a fourth role or a new
            // create path cannot slip a hosted topic past it.
            var actorsWithATopic = _h.AllNotificationSettings.Select(s => s.UserId).ToHashSet();

            foreach (var terminal in _h.Inserted)
            {
                var hasTopic = actorsWithATopic.Contains(terminal.ActorId.ToString());

                hasTopic.ShouldBe(terminal.Role != TerminalRole.Hosted,
                    $"{terminal.ExternalTerminalId} is {terminal.Role}; only a box (Host or Standalone) owns a topic");
            }
        }

        private async Task<Terminal> CreateAsync(
            TerminalRole role,
            string? externalTerminalId = "TRM-001",
            string? serialNumber = "SN-001",
            Guid? pdvId = null,
            Guid? parentTerminalId = null)
        {
            var before = _h.Inserted.Count;

            // A fresh Actor per create: the harness hands out one fixed actor by default, and this file
            // is entirely about WHOSE actor a topic was registered for.
            _h.ActorReturnedByCreate = TerminalCrudCharacterizationHarness.NewActor(
                Guid.NewGuid(), "name", "code", "desc", isActive: true);

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: externalTerminalId, serialNumber: serialNumber);
            input.Role = role;
            input.PdvId = pdvId;
            input.ParentTerminalId = parentTerminalId;

            await _h.Sut.CreateWithActorAsync(input);

            _h.Inserted.Count.ShouldBe(before + 1);
            return _h.Inserted[^1];
        }
    }
}
