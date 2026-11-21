// ---------------------------------------------------------------------------------------------
//  S2.3 - Terminal.Role, the DERIVED role property
//
//  Role is computed from PdvId + ParentTerminalId and stored nowhere (ADR-008). These are not
//  characterization tests - Role is new - but the last group in this file IS a no-regression gate:
//  it drives the REAL production create path and asserts that every row it can produce today reads
//  Standalone. That is the property the whole additive design rests on, because it is what makes
//  the migration need no backfill.
//
//  If one of these goes red, read it before touching anything:
//    * the derivation group  -> the role model changed; that is a design decision, not a test bug.
//    * the fleet group       -> a create path can now produce a non-Standalone row, which means
//                               something started writing ParentTerminalId or a null PdvId. In E2
//                               nothing is supposed to.
//    * the model group       -> Role became a mapped column, or ParentTerminalId grew a navigation
//                               and with it an EF-generated index. Both change the schema EF builds.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Data;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalRoleTests
    {
        private static readonly Guid Merchant = Guid.Parse("33333333-3333-3333-3333-333333333333");
        private static readonly Guid Host = Guid.Parse("44444444-4444-4444-4444-444444444444");

        // ============================================================== the derivation, all four shapes

        /// <summary>
        /// A merchant and no parent. Every terminal that existed before multi-merchant has exactly
        /// this shape, which is why the migration writes nothing.
        /// </summary>
        [Fact]
        public void Role_IsStandalone_WhenTheRowNamesAMerchantAndNoHost()
        {
            var terminal = NewTerminal(pdvId: Merchant, parentTerminalId: null);

            terminal.Role.ShouldBe(TerminalRole.Standalone);
        }

        /// <summary>
        /// No merchant and no parent: the box itself. It authenticates and owns the ntfy topic; it
        /// has nothing to settle, and the null PdvId is how it says so (ADR-004).
        /// </summary>
        [Fact]
        public void Role_IsHost_WhenTheRowNamesNeitherMerchantNorHost()
        {
            var terminal = NewTerminal(pdvId: null, parentTerminalId: null);

            terminal.Role.ShouldBe(TerminalRole.Host);
        }

        /// <summary>A merchant and a parent: one merchant on a box. The row that takes the money.</summary>
        [Fact]
        public void Role_IsHosted_WhenTheRowNamesBothAMerchantAndAHost()
        {
            var terminal = NewTerminal(pdvId: Merchant, parentTerminalId: Host);

            terminal.Role.ShouldBe(TerminalRole.Hosted);
        }

        /// <summary>
        /// The fourth combination has no role, and the property says so instead of inventing one.
        /// CK_Terminals_ParentTerminalId_PdvId_Role makes it unreachable from the database; it stays
        /// reachable in memory on an entity that was never persisted, and that is the caller this
        /// throw is for.
        /// </summary>
        [Fact]
        public void Role_Throws_WhenTheRowNamesAHostButNoMerchant()
        {
            var terminal = NewTerminal(pdvId: null, parentTerminalId: Host);

            var ex = Should.Throw<InvalidOperationException>(() => { _ = terminal.Role; });

            ex.Message.ShouldContain(Host.ToString());
            ex.Message.ShouldContain("CK_Terminals_ParentTerminalId_PdvId_Role");
        }

        /// <summary>
        /// SURPRISE, and the reason the pre-flight audit gates on it: TerminalManager
        /// .CreateFlexibleAsync substitutes Guid.Empty when a create request omits the PDV, so
        /// "no merchant" already has a second spelling that predates this work. Guid.Empty is NOT
        /// null, so such a row reads Standalone - a Standalone terminal whose merchant does not
        /// resolve. Role must not paper over that by treating it as a Host: a Host is a deliberate
        /// provisioning act, and one of those rows is a defect.
        /// </summary>
        [Fact]
        public void Role_TreatsAnAllZeroPdvIdAsStandalone_NotAsAHost()
        {
            var terminal = NewTerminal(pdvId: Guid.Empty, parentTerminalId: null);

            terminal.Role.ShouldBe(TerminalRole.Standalone);
            terminal.Role.ShouldNotBe(TerminalRole.Host);
        }

        /// <summary>
        /// ADR-008: the role model is orthogonal to the hardware model. Sweeping IsSoftPos and
        /// TerminalTypeId over each role shape must not move the answer - if it ever does, the two
        /// classifications have been entangled and "a hosted terminal on an Ingenico" has stopped
        /// being expressible.
        /// </summary>
        [Fact]
        public void Role_IsIndependentOfIsSoftPosAndTerminalTypeId()
        {
            var shapes = new (Guid? PdvId, Guid? ParentTerminalId, TerminalRole Expected)[]
            {
                (Merchant, null, TerminalRole.Standalone),
                (null,     null, TerminalRole.Host),
                (Merchant, Host, TerminalRole.Hosted)
            };

            var terminalTypeIds = new[] { Guid.Empty, Guid.NewGuid(), Guid.NewGuid() };
            var observed = 0;

            foreach (var (pdvId, parentTerminalId, expected) in shapes)
            {
                foreach (var typeId in terminalTypeIds)
                {
                    foreach (var isSoftPos in new[] { true, false })
                    {
                        var terminal = NewTerminal(pdvId, parentTerminalId);
                        terminal.TerminalTypeId = typeId;
                        terminal.IsSoftPos = isSoftPos;

                        terminal.Role.ShouldBe(
                            expected,
                            $"role moved for IsSoftPos={isSoftPos}, TerminalTypeId={typeId}");
                        observed++;
                    }
                }
            }

            observed.ShouldBe(shapes.Length * terminalTypeIds.Length * 2);
        }

        // =========================================================== the fleet gate - production path

        /// <summary>
        /// THE GATE. Drives the real TerminalsAppService.CreateWithActorAsync over the shapes the
        /// production create path can actually produce today - hardware and SoftPOS, with a merchant
        /// and without one - and reads the role off the rows that were inserted.
        ///
        /// EVERY row must be Standalone, with a null ParentTerminalId. No create path in E2 writes
        /// the parent column, so no host and no hosted row can exist yet, which is precisely why
        /// 20260822090000_AddTerminalParentTerminalId needs no backfill.
        ///
        /// <para>
        /// E2 predicted this gate would go red once Epic 3 taught the create path about hosts. IT DID
        /// NOT, and that is the interesting part: Epic 3 made a Host something the caller has to ASK
        /// for. "No PDV" already meant "the back office did not send one" long before it could have
        /// meant "provision a box", so none of the six shapes below - which is every shape a
        /// pre-Epic-3 client can produce - changed meaning. The new shapes are covered by
        /// TerminalRoleCreationTests; this gate keeps watching the old ones.
        /// </para>
        /// </summary>
        [Fact]
        public async Task FleetGate_EveryRowTheProductionCreatePathProducesToday_IsStandalone()
        {
            var rows = await CreateFleetAsync();

            rows.Count.ShouldBe(6);

            foreach (var (label, terminal) in rows)
            {
                terminal.ParentTerminalId.ShouldBeNull(
                    $"'{label}' acquired a parent, but nothing in E2 writes ParentTerminalId.");
                terminal.PdvId.ShouldNotBeNull(
                    $"'{label}' was stored with a null PdvId, which now means Host.");
                terminal.Role.ShouldBe(
                    TerminalRole.Standalone,
                    $"'{label}' did not resolve to Standalone.");
            }

            rows.Select(r => r.Terminal.Role).Distinct().ShouldHaveSingleItem()
                .ShouldBe(TerminalRole.Standalone);
        }

        /// <summary>
        /// The same fleet, seen the other way round: no row is a Host and no row is Hosted. Stated
        /// separately from the assertion above because a mistake that made Role return a constant
        /// would satisfy one of them and not the other.
        /// </summary>
        [Fact]
        public async Task FleetGate_NoRowTheProductionCreatePathProducesToday_IsAHostOrHosted()
        {
            var rows = await CreateFleetAsync();

            rows.ShouldNotContain(r => r.Terminal.Role == TerminalRole.Host);
            rows.ShouldNotContain(r => r.Terminal.Role == TerminalRole.Hosted);
        }

        // ==================================================================== the EF model, unchanged

        /// <summary>
        /// Role is derived, so it must not appear in the model. A mapped Role would be a second
        /// source of truth and a column the migration never created.
        /// </summary>
        [Fact]
        public void Model_DoesNotMapRole_AndDeclaresNoTerminalRoleColumn()
        {
            var entityType = BuildModel().FindEntityType(typeof(Terminal))!;

            entityType.FindProperty(nameof(Terminal.Role)).ShouldBeNull();
            entityType.GetProperties().ShouldNotContain(p => p.Name.Contains("Role", StringComparison.Ordinal));
        }

        /// <summary>
        /// ParentTerminalId is mapped as a plain optional scalar - no navigation, and therefore no
        /// EF-generated index. The real FK and the two unique indexes are installed by the migration,
        /// which is the only place they can be written for PostgreSQL and Oracle at once.
        /// </summary>
        [Fact]
        public void Model_MapsParentTerminalIdAsAnOptionalScalar_WithNoNavigationAndNoIndex()
        {
            var entityType = BuildModel().FindEntityType(typeof(Terminal))!;

            var property = entityType.FindProperty(nameof(Terminal.ParentTerminalId));
            property.ShouldNotBeNull();
            property!.ClrType.ShouldBe(typeof(Guid?));
            property.IsNullable.ShouldBeTrue();
            property.GetColumnName().ShouldBe("ParentTerminalId");

            entityType.GetNavigations().ShouldBeEmpty();
            entityType.GetForeignKeys().ShouldNotContain(fk =>
                fk.Properties.Any(p => p.Name == nameof(Terminal.ParentTerminalId)));
            entityType.GetIndexes().ShouldBeEmpty();
        }

        /// <summary>PdvId is optional in the model, matching the column the migration widened.</summary>
        [Fact]
        public void Model_MapsPdvIdAsOptional()
        {
            var entityType = BuildModel().FindEntityType(typeof(Terminal))!;

            var property = entityType.FindProperty(nameof(Terminal.PdvId));
            property.ShouldNotBeNull();
            property!.ClrType.ShouldBe(typeof(Guid?));
            property.IsNullable.ShouldBeTrue();
            property.GetColumnName().ShouldBe("PdvId");
        }

        /// <summary>
        /// SUITE REGENERATION GUARD. PdvId lives in the Suite-generated TerminalBase, not in the
        /// Extended partial, so it is the one property of this design that an ABP Suite regeneration
        /// can silently revert. .suite/entities/Terminals.json has been set to IsNullable = true so
        /// that regeneration reproduces Guid?; this test is what fails if it is ever regenerated
        /// from a model that says otherwise, instead of the whole Host role quietly disappearing.
        /// </summary>
        [Fact]
        public void SuiteRegenerationGuard_PdvId_IsStillNullable()
        {
            var pdvId = typeof(Terminal).GetProperty(nameof(Terminal.PdvId));

            pdvId.ShouldNotBeNull();
            pdvId!.PropertyType.ShouldBe(typeof(Guid?));
        }

        /// <summary>
        /// The other half of the same guard, and the half a compiler error would NOT have caught.
        ///
        /// <para>
        /// Flipping IsNullable in .suite/entities/Terminals.json does not only change the entity — Suite
        /// generates the DTOs from the same model, so a regeneration would widen TerminalDto.PdvId,
        /// TerminalCreateDto.PdvId and TerminalUpdateDto.PdvId to Guid? as well. That is a silent change
        /// to the back-office API contract: the entity being nullable is a deliberate design decision
        /// (ADR-004, a Host owns no merchant), the wire contract being nullable is not, and nothing in
        /// the build would fail to tell us. These three assertions are what fails instead.
        /// </para>
        /// </summary>
        [Theory]
        [InlineData(typeof(TerminalDto))]
        [InlineData(typeof(TerminalCreateDto))]
        [InlineData(typeof(TerminalUpdateDto))]
        public void SuiteRegenerationGuard_TheWireContractPdvId_IsStillNonNullable(Type dtoType)
        {
            var pdvId = dtoType.GetProperty("PdvId");

            pdvId.ShouldNotBeNull();
            pdvId!.PropertyType.ShouldBe(
                typeof(Guid),
                $"{dtoType.Name}.PdvId must stay a non-nullable Guid. The ENTITY is Guid? on purpose " +
                "(a Host has no merchant); widening the DTO would change the back-office API contract " +
                "as a side effect of a Suite regeneration.");
        }

        // --------------------------------------------------------------------------------- helpers

        private sealed record FleetRow(string Label, Terminal Terminal);

        /// <summary>
        /// Six rows, each from the real create path on its own harness: hardware and SoftPOS, each
        /// with an explicit merchant, with the merchant omitted, and with a bill group attached.
        /// </summary>
        private static async Task<List<FleetRow>> CreateFleetAsync()
        {
            var rows = new List<FleetRow>();

            rows.Add(new FleetRow("hardware, explicit merchant",
                await CreateAsync("HW-PDV", terminalTypeCode: null, pdvId: Merchant)));
            rows.Add(new FleetRow("hardware, merchant omitted",
                await CreateAsync("HW-NOPDV", terminalTypeCode: null, pdvId: null)));
            rows.Add(new FleetRow("hardware, bill group",
                await CreateAsync("HW-BG", terminalTypeCode: "TPE", pdvId: Merchant, billGroupId: "BG1")));
            rows.Add(new FleetRow("softpos, explicit merchant",
                await CreateAsync("SP-PDV", terminalTypeCode: "SoftPOS", pdvId: Merchant)));
            rows.Add(new FleetRow("softpos, merchant omitted",
                await CreateAsync("SP-NOPDV", terminalTypeCode: "SoftPOS", pdvId: null)));
            rows.Add(new FleetRow("softpos, bill group",
                await CreateAsync("SP-BG", terminalTypeCode: "softpos", pdvId: Merchant, billGroupId: "BG2")));

            return rows;
        }

        private static async Task<Terminal> CreateAsync(
            string discriminator,
            string? terminalTypeCode,
            Guid? pdvId,
            string? billGroupId = null)
        {
            var harness = new TerminalCrudCharacterizationHarness();

            // The merchant this fleet stands on accepts SoftPOS - it has a SoftPOS merchant code.
            // The gate is about ROLE, not about capability, so the SoftPOS shapes here have to be
            // creatable; without this they are refused by GuardPdvAcceptsSoftPosAsync and the gate
            // would be measuring the wrong thing.
            if (pdvId.HasValue && pdvId.Value != Guid.Empty)
            {
                harness.GivenSoftPosCapablePdv(pdvId.Value, Guid.NewGuid());
            }

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-" + discriminator,
                serialNumber: "SN-" + discriminator,
                terminalTypeCode: terminalTypeCode);

            input.PdvId = pdvId;
            input.BillGroupId = billGroupId;

            await harness.Sut.CreateWithActorAsync(input);

            return harness.Inserted.ShouldHaveSingleItem();
        }

        /// <summary>
        /// A terminal built through the production constructor, then given the two columns the role
        /// is derived from. PdvId is assigned after construction because the Suite constructor still
        /// takes a non-nullable Guid.
        ///
        /// <para>
        /// It still does, after Epic 3: <c>TerminalManager.CreateFlexibleAsync</c> writes the real
        /// null onto the entity immediately after construction, exactly the way it already writes
        /// IsSoftPos, rather than widening a signature that lives inside the
        /// <c>&lt;suite-custom-code-autogenerated&gt;</c> region and that a regeneration is free to
        /// narrow again.
        /// </para>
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
                serialNumber: "SN-ROLE",
                installationDate: new DateTime(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc),
                lastActivity: new DateTime(2026, 3, 2, 9, 0, 0, DateTimeKind.Utc),
                batteryLevel: 100,
                signalStrength: -50,
                temperature: 30.0,
                uptime: 1L,
                lastRebootTime: new DateTime(2026, 3, 3, 10, 0, 0, DateTimeKind.Utc),
                configurationHash: "CFG",
                imprint: "IMP",
                publicKey: "PK",
                parentActorId: Guid.NewGuid(),
                externalTerminalId: "TRM-ROLE");

            terminal.PdvId = pdvId;
            terminal.ParentTerminalId = parentTerminalId;

            return terminal;
        }

        private static Microsoft.EntityFrameworkCore.Metadata.IModel BuildModel()
            => new POSAuthenticationDbContext(
                new DbContextOptionsBuilder<POSAuthenticationDbContext>()
                    .UseSqlite("Data Source=:memory:")
                    .Options).Model;
    }
}
