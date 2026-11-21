// ---------------------------------------------------------------------------------------------
//  Terminal -> GetTerminalByCodeResponse, through the REAL AutoMapper profile.
//
//  WHY THIS FILE EXISTS
//  --------------------
//  Two of the ForMember lines in POSAuthenticationApplicationAutoMapperProfile are load-bearing and
//  were, until this file, guarded by a code comment and nothing else. Both exist for the same
//  reason: protobuf string setters throw ArgumentNullException on null, and AutoMapper's default
//  conversion of a NULLABLE Guid to a string yields null - it null-propagates the source member
//  rather than calling Nullable<Guid>.ToString(), which would have returned "".
//
//  Since multi-merchant, TWO columns on Terminal are Guid?:
//      PdvId            - null on a Host (S2.2 / ADR-004)
//      ParentTerminalId - null on a Host and on every Standalone, i.e. the whole fleet today
//
//  So a mistake on either line does not fail loudly at configuration time; it fails at RUNTIME, on
//  the gRPC GetTerminalByCode path, for whichever rows happen to hold a null there. Deleting the
//  ParentTerminalId line breaks the mapping for EVERY terminal in the fleet. Leaving PdvId on the
//  naive .ToString() breaks it for every Host - which is exactly the defect this file was written
//  with, and the HostRow test below is what caught it.
//
//  These tests therefore map REAL Terminal entities, in all three role shapes, through the REAL
//  profile, and assert the mapped values against the values read back off the source entity. Each
//  role shape is a separate test so that a regression names the shape it broke.
// ---------------------------------------------------------------------------------------------

using System;
using AutoMapper;
using CMIBills.POSAuthentication.ObjectMapping;
using CMIBills.POSAuthentication.Terminals;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.ObjectMapping
{
    public class TerminalToGrpcResponseMappingTests
    {
        private static readonly Guid Merchant = Guid.Parse("aaaaaaaa-1111-4111-8111-aaaaaaaaaaaa");
        private static readonly Guid HostTerminal = Guid.Parse("bbbbbbbb-2222-4222-8222-bbbbbbbbbbbb");

        /// <summary>The production profile, configured exactly as the service configures it.</summary>
        private static readonly IMapper Mapper =
            new MapperConfiguration(cfg => cfg.AddProfile<POSAuthenticationApplicationAutoMapperProfile>())
                .CreateMapper();

        // ============================================================================ the three shapes

        /// <summary>
        /// STANDALONE - a merchant, no host. Every terminal in the fleet today.
        /// PdvId must carry the merchant guid; ParentTerminalId must be "" and NOT null, because the
        /// protobuf setter rejects null and this row has no parent.
        /// </summary>
        [Fact]
        public void Standalone_MapsTheMerchantGuid_AndAnEmptyParentTerminalId()
        {
            var terminal = NewTerminal(pdvId: Merchant, parentTerminalId: null);
            terminal.Role.ShouldBe(TerminalRole.Standalone);

            var response = Mapper.Map<Terminal, GetTerminalByCodeResponse>(terminal);

            response.PdvId.ShouldBe(terminal.PdvId!.Value.ToString());
            Guid.Parse(response.PdvId).ShouldBe(terminal.PdvId!.Value);
            response.ParentTerminalId.ShouldBe(string.Empty);
        }

        /// <summary>
        /// HOST - the physical box: no merchant of its own, no host above it. Both nullable columns
        /// are null, so BOTH must map to "".
        ///
        /// <para>
        /// This is the test that fails if PdvId is mapped with the naive <c>src.PdvId.ToString()</c>:
        /// AutoMapper null-propagates the nullable source member and hands the protobuf setter a
        /// null, so gRPC GetTerminalByCode throws for every Host in the fleet.
        /// </para>
        /// </summary>
        [Fact]
        public void Host_MapsBothNullableGuidsToEmptyStrings_AndDoesNotThrow()
        {
            var terminal = NewTerminal(pdvId: null, parentTerminalId: null);
            terminal.Role.ShouldBe(TerminalRole.Host);

            var response = Should.NotThrow(() => Mapper.Map<Terminal, GetTerminalByCodeResponse>(terminal));

            response.PdvId.ShouldBe(string.Empty);
            response.ParentTerminalId.ShouldBe(string.Empty);
        }

        /// <summary>
        /// HOSTED - a merchant AND a host. Both nullable columns carry a value, so both must survive
        /// the mapping as their guid strings; neither may be flattened to "".
        /// </summary>
        [Fact]
        public void Hosted_MapsBothTheMerchantGuidAndTheHostGuid()
        {
            var terminal = NewTerminal(pdvId: Merchant, parentTerminalId: HostTerminal);
            terminal.Role.ShouldBe(TerminalRole.Hosted);

            var response = Mapper.Map<Terminal, GetTerminalByCodeResponse>(terminal);

            response.PdvId.ShouldBe(terminal.PdvId!.Value.ToString());
            response.ParentTerminalId.ShouldBe(terminal.ParentTerminalId!.Value.ToString());
            Guid.Parse(response.PdvId).ShouldBe(terminal.PdvId!.Value);
            Guid.Parse(response.ParentTerminalId).ShouldBe(terminal.ParentTerminalId!.Value);

            // The two guids are distinct on the source, so they must be distinct on the destination:
            // a mapping that copied one column onto both fields would satisfy the assertions above
            // only by accident, and this rules it out.
            response.ParentTerminalId.ShouldNotBe(response.PdvId);
        }

        // ==================================================== the shapes seen together, one assertion

        /// <summary>
        /// All three shapes in one pass, stated as a table. The per-shape tests above name the shape
        /// that broke; this one guarantees the three answers are actually DIFFERENT, which is the
        /// property a stubbed or constant mapping would violate while still passing a single case.
        /// </summary>
        [Fact]
        public void EveryRoleShape_ProducesItsOwnNonNullPairOfIds()
        {
            var cases = new (string Label, Guid? PdvId, Guid? ParentTerminalId)[]
            {
                ("standalone", Merchant, null),
                ("host",       null,     null),
                ("hosted",     Merchant, HostTerminal)
            };

            var observed = 0;

            foreach (var (label, pdvId, parentTerminalId) in cases)
            {
                var terminal = NewTerminal(pdvId, parentTerminalId);

                var response = Mapper.Map<Terminal, GetTerminalByCodeResponse>(terminal);

                response.PdvId.ShouldNotBeNull($"'{label}' mapped PdvId to null; protobuf rejects null.");
                response.ParentTerminalId.ShouldNotBeNull(
                    $"'{label}' mapped ParentTerminalId to null; protobuf rejects null.");

                response.PdvId.ShouldBe(
                    pdvId.HasValue ? pdvId.Value.ToString() : string.Empty,
                    $"'{label}' mapped the wrong PdvId.");
                response.ParentTerminalId.ShouldBe(
                    parentTerminalId.HasValue ? parentTerminalId.Value.ToString() : string.Empty,
                    $"'{label}' mapped the wrong ParentTerminalId.");

                // The rest of the row must still arrive - a mapping that only got the two nullable
                // columns right would otherwise pass while having broken everything else.
                response.Id.ShouldBe(terminal.Id.ToString(), $"'{label}' lost Id.");
                response.SerialNumber.ShouldBe(terminal.SerialNumber, $"'{label}' lost SerialNumber.");
                response.ActorId.ShouldBe(terminal.ActorId.ToString(), $"'{label}' lost ActorId.");
                response.ParentActorId.ShouldBe(
                    terminal.ParentActorId.ToString(), $"'{label}' lost ParentActorId.");

                observed++;
            }

            observed.ShouldBe(cases.Length);
        }

        // --------------------------------------------------------------------------------- helpers

        /// <summary>
        /// A terminal through the production constructor, then given the two columns the role is
        /// derived from. PdvId is assigned afterwards because the Suite constructor still takes a
        /// non-nullable Guid - the same thing TerminalManager.CreateFlexibleAsync does.
        /// </summary>
        private static Terminal NewTerminal(Guid? pdvId, Guid? parentTerminalId)
        {
            var terminal = new Terminal(
                id: Guid.NewGuid(),
                actorId: Guid.NewGuid(),
                pdvId: pdvId ?? Guid.NewGuid(),
                terminalBrandId: Guid.NewGuid(),
                terminalModelId: Guid.NewGuid(),
                terminalOsId: Guid.NewGuid(),
                terminalTypeId: Guid.NewGuid(),
                terminalCapacityId: Guid.NewGuid(),
                terminalStatusId: Guid.NewGuid(),
                serialNumber: "SN-MAP",
                installationDate: new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc),
                lastActivity: new DateTime(2026, 3, 2, 9, 0, 0, DateTimeKind.Utc),
                batteryLevel: 77,
                signalStrength: -50,
                temperature: 30.0,
                uptime: 1L,
                lastRebootTime: new DateTime(2026, 3, 3, 10, 0, 0, DateTimeKind.Utc),
                configurationHash: "CFG",
                imprint: "IMP",
                publicKey: "PK",
                parentActorId: Guid.NewGuid(),
                externalTerminalId: "TRM-MAP");

            terminal.PdvId = pdvId;
            terminal.ParentTerminalId = parentTerminalId;

            return terminal;
        }
    }
}
