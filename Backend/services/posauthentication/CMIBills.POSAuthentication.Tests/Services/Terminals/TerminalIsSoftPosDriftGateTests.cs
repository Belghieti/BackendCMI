// ---------------------------------------------------------------------------------------------
//  DRIFT GATE - S0.3 Terminal.IsSoftPos vs Terminal.TerminalTypeId
//
//  WHAT THIS GATE IS FOR
//  ---------------------
//  A terminal carries TWO independent answers to "is this a SoftPOS?":
//      * Terminals."TerminalTypeId"  - an FK into the MerchantConfiguration TerminalTypes table,
//                                      whose seeded rows are named "TPE" and "SoftPOS".
//      * Terminals."IsSoftPos"       - a boolean derived ONCE, at creation, from the REQUEST STRING
//                                      CreateTerminalWithActorDto.TerminalTypeCode.
//
//  The single production derivation site is TerminalsAppService.CreateWithActorAsync:
//
//      bool isSoftPos = string.Equals(input.TerminalTypeCode, "SoftPOS", StringComparison.OrdinalIgnoreCase);
//
//  TerminalTypeId is NOT an input to that expression, and nothing anywhere reconciles the two
//  afterwards. So the two fields CAN disagree by construction, and the API returns 2xx when they do.
//  Terminal.IsSoftPos's own XML doc states this decoupling is deliberate ("the TerminalType Guid is
//  seeded randomly per environment ... this flag is the authoritative source") - what is missing is
//  anything that keeps the pair CONSISTENT once both are stored.
//
//  These tests are CHARACTERIZATION, not specification: they describe the derivation AS IT IS TODAY
//  on branch feature/multimerchant-tpe and are expected to be GREEN. They run entirely in memory -
//  no database, no environment variable, no opt-in - so any change to the derivation goes RED in CI
//  on its own. If one fails, re-read TerminalsAppService.CreateWithActorAsync before touching
//  anything: red means the derivation moved, which is a decision to review, not a test to repair.
//
//  THE OTHER HALF OF THIS GATE IS DATA, NOT CODE
//  ---------------------------------------------
//  Code can only prove that drift is REACHABLE. Whether live rows have ALREADY drifted is a question
//  about data, and it must be answered BEFORE the multi-merchant model changes land, otherwise any
//  drift found later gets attributed to that work. The runnable queries and the instructions for
//  both environments (dev = PostgreSQL, QA = Oracle) live next to this file in:
//
//      Services/Terminals/DriftQueries/README.md
//      Services/Terminals/DriftQueries/issoftpos_drift.postgres.sql
//      Services/Terminals/DriftQueries/issoftpos_drift.oracle.sql
//
//  RELATED CHARACTERIZATIONS (deliberately not duplicated here)
//      B12 - TerminalCreateWithActorCharacterizationTests: the ordinal-ignore-case literal match.
//      B13 - TerminalCreateWithActorCharacterizationTests: the single drifted row.
//      B21 - TerminalDto exposes neither IsSoftPos nor the mode flags, so drift is invisible to the UI.
//      B32 - TerminalUpdateWithActorCharacterizationTests: no update path can repair IsSoftPos,
//            not even one that changes TerminalTypeId. Drift is therefore PERMANENT once written.
//      B33 - TerminalSoftPosProvisioningAndDeleteCharacterizationTests: SetSoftPosDeviceCodeAsync
//            gates on the persisted flag, so a drifted SoftPOS can never be activated.
//      B40 - TerminalPersistenceModelCharacterizationTests: the AddTerminalIsSoftPos migration
//            back-fills nothing, so every pre-migration row is IsSoftPos = false whatever its type.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Terminals;
using Shouldly;
using Xunit;

namespace CMIBills.POSAuthentication.Tests.Services.Terminals
{
    public class TerminalIsSoftPosDriftGateTests
    {
        /// <summary>
        /// Stands for the seeded "SoftPOS" row of MerchantConfiguration.TerminalTypes. The real Guid
        /// is generated per environment by MerchantConfigurationDataSeeder, so no fixed value exists
        /// to assert against - what matters is that the SAME id appears on rows that disagree.
        /// </summary>
        private static readonly Guid SoftPosTypeId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        /// <summary>Stands for the seeded "TPE" row of MerchantConfiguration.TerminalTypes.</summary>
        private static readonly Guid TpeTypeId = Guid.Parse("22222222-2222-2222-2222-222222222222");

        /// <summary>
        /// The TerminalTypeId values swept over. Guid.Empty is the value TerminalManager
        /// .CreateFlexibleAsync substitutes when the request omits the field, and null is how the
        /// request omits it - both are real production states, not synthetic ones.
        /// </summary>
        private static readonly Guid?[] TerminalTypeIds = { SoftPosTypeId, TpeTypeId, Guid.Empty, null };

        /// <summary>
        /// The TerminalTypeCode alphabet swept over: the exact literal, its casings, the near misses
        /// a hand-written payload actually produces, and the three "absent" shapes. The back office
        /// CreateModal sends NONE of these - it sends no TerminalTypeCode at all, i.e. the null case.
        /// </summary>
        private static readonly string?[] TerminalTypeCodes =
        {
            null,
            "",
            "   ",
            "SoftPOS",
            "softpos",
            "SOFTPOS",
            "SoftPos",
            "sOfTpOs",
            " SoftPOS",
            "SoftPOS ",
            "Soft POS",
            "SOFT-POS",
            "TPE",
            "tpe",
            "Hardware"
        };

        // ================================================================== the derivation invariant

        /// <summary>
        /// THE GATE. Sweeps the full TerminalTypeCode x TerminalTypeId cross product through the real
        /// TerminalsAppService.CreateWithActorAsync and reads IsSoftPos back off the persisted rows.
        /// Three facts are pinned, and any change to the derivation breaks at least one of them:
        ///
        ///   (1) Hold the code, vary the type id -> the answer never moves. TerminalTypeId
        ///       contributes NOTHING. This is the assertion that goes red the day someone makes the
        ///       derivation consider the type id (which is the fix), and it needs no database.
        ///   (2) Hold the type id, vary the code -> the answer flips. The SAME reference type - the
        ///       SoftPOS one included - yields both true and false rows. That is drift, demonstrated
        ///       on the production path rather than argued from the source.
        ///   (3) The exact set of codes that yield true, which pins the literal "SoftPOS" and the
        ///       OrdinalIgnoreCase comparison. Trimming, separators and casing behave as recorded.
        /// </summary>
        [Fact]
        public async Task DriftGate_IsSoftPosIsDerivedFromTerminalTypeCodeAlone_TerminalTypeIdHasZeroInfluence()
        {
            var observations = await SweepDerivationAsync();

            observations.Count.ShouldBe(TerminalTypeCodes.Length * TerminalTypeIds.Length);

            // (1) ---- the code alone decides -------------------------------------------------------
            foreach (var byCode in observations.GroupBy(o => o.TerminalTypeCode, StringComparer.Ordinal))
            {
                var answers = byCode.Select(o => o.StoredIsSoftPos).Distinct().ToList();

                answers.Count.ShouldBe(
                    1,
                    $"TerminalTypeCode {Describe(byCode.Key)} produced more than one IsSoftPos value across "
                    + "the TerminalTypeId sweep. TerminalTypeId has become an input to the derivation in "
                    + "TerminalsAppService.CreateWithActorAsync. That is very likely the DESIRED change - "
                    + "review it together with this gate and rewrite the gate deliberately.");
            }

            // (2) ---- the same reference type yields both answers ----------------------------------
            foreach (var byTypeId in observations.GroupBy(o => o.StoredTerminalTypeId))
            {
                var answers = byTypeId.Select(o => o.StoredIsSoftPos).Distinct().ToList();

                var complaint =
                    $"TerminalTypeId {byTypeId.Key} no longer produces both IsSoftPos values. Either the "
                    + "derivation changed, or the code alphabet above lost its matching or its "
                    + "non-matching entries.";

                answers.Count.ShouldBe(2, complaint);
                answers.Contains(true).ShouldBeTrue(complaint);
                answers.Contains(false).ShouldBeTrue(complaint);
            }

            // (3) ---- the exact accepted alphabet --------------------------------------------------
            var codesThatYieldSoftPos = observations
                .Where(o => o.StoredIsSoftPos)
                .Select(o => o.TerminalTypeCode!)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(c => c, StringComparer.Ordinal)
                .ToList();

            var expected = new[] { "SoftPOS", "softpos", "SOFTPOS", "SoftPos", "sOfTpOs" }
                .OrderBy(c => c, StringComparer.Ordinal);

            string.Join(" | ", codesThatYieldSoftPos).ShouldBe(
                string.Join(" | ", expected),
                "The set of TerminalTypeCode values accepted as SoftPOS changed. The derivation is an "
                + "OrdinalIgnoreCase equality against the bare literal \"SoftPOS\": it does not trim, and "
                + "it does not tolerate separators.");

            // A missing, blank or mistyped code is never rejected - the sweep completed for all of
            // them - it silently yields false. That silence is what makes drift routine.
            observations
                .Where(o => o.TerminalTypeCode is null or "" or "   ")
                .ShouldAllBe(o => !o.StoredIsSoftPos);
        }

        /// <summary>
        /// The drift mechanism as a single reproducible pair of rows, asserted row-against-row rather
        /// than against literals this test supplied.
        ///
        /// Row A is what the back office CreateModal sends: a TerminalTypeId pointing at the seeded
        /// SoftPOS type and NO TerminalTypeCode. Row B is what a provisioning payload sends: the same
        /// type id, plus the code. Both succeed. They then carry the SAME TerminalTypeId and OPPOSITE
        /// IsSoftPos values, and the disagreement has teeth: row A also went down the hardware branch
        /// and was given a hardware imprint, and had a SerialNumber forced on it, because that branch
        /// keys off the flag too.
        /// </summary>
        [Fact]
        public async Task DriftGate_OneTerminalTypeIdProducesTwoDisagreeingRows_AndTheHardwareBranchFollowsTheFlag()
        {
            var backOffice = await CreateTerminalAsync(
                terminalTypeCode: null, terminalTypeId: SoftPosTypeId, discriminator: "BACKOFFICE");

            var provisioned = await CreateTerminalAsync(
                terminalTypeCode: "SoftPOS", terminalTypeId: SoftPosTypeId, discriminator: "PROVISIONED");

            // Same reference type - the value is read off both rows, never restated from the test.
            backOffice.TerminalTypeId.ShouldBe(provisioned.TerminalTypeId);

            // ... and yet the rows disagree about what kind of terminal they are.
            backOffice.IsSoftPos.ShouldNotBe(provisioned.IsSoftPos);
            backOffice.IsSoftPos.ShouldBeFalse();
            provisioned.IsSoftPos.ShouldBeTrue();

            // The consequence, not just the label: the drifted row was treated as hardware end to end.
            backOffice.Imprint.ShouldNotBeNullOrEmpty();
            backOffice.SerialNumber.ShouldNotBeNullOrEmpty();

            provisioned.Imprint.ShouldBe(string.Empty);
        }

        // --------------------------------------------------------------------------------- helpers

        /// <summary>One row produced by the production create path, plus the request that produced it.</summary>
        private sealed record Observation(
            string? TerminalTypeCode,
            Guid? RequestedTerminalTypeId,
            Guid StoredTerminalTypeId,
            bool StoredIsSoftPos);

        private static async Task<List<Observation>> SweepDerivationAsync()
        {
            var observations = new List<Observation>();
            var index = 0;

            foreach (var code in TerminalTypeCodes)
            {
                foreach (var typeId in TerminalTypeIds)
                {
                    var stored = await CreateTerminalAsync(code, typeId, discriminator: $"SWEEP-{index++:D3}");

                    observations.Add(new Observation(code, typeId, stored.TerminalTypeId, stored.IsSoftPos));
                }
            }

            return observations;
        }

        /// <summary>
        /// Drives the real TerminalsAppService.CreateWithActorAsync once and returns the row that was
        /// actually inserted. A fresh harness per call keeps the create-time uniqueness guards out of
        /// the way, so the sweep measures the derivation and nothing else.
        /// </summary>
        private static async Task<Terminal> CreateTerminalAsync(
            string? terminalTypeCode,
            Guid? terminalTypeId,
            string discriminator)
        {
            var harness = new TerminalCrudCharacterizationHarness();

            var input = TerminalCrudCharacterizationHarness.CreateRequest(
                externalTerminalId: "TRM-" + discriminator,
                serialNumber: "SN-" + discriminator,
                terminalTypeCode: terminalTypeCode);

            input.TerminalTypeId = terminalTypeId;

            await harness.Sut.CreateWithActorAsync(input);

            return harness.Inserted.ShouldHaveSingleItem();
        }

        private static string Describe(string? code)
            => code is null ? "<null>" : $"'{code}'";
    }
}
