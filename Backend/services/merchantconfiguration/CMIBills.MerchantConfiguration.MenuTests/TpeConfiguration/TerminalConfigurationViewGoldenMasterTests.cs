// Golden master for the terminal-configuration view — ORACLE LINE.
//
// The dev (PostgreSQL) branch carries a much larger version of this class. It is NOT ported here,
// deliberately. Nearly every assertion in it pins the view's SQL TEXT the PostgreSQL way and cannot
// hold on this chain:
//
//   * unquoted column aliases          AS merchant_name      Oracle writes AS "merchant_name"
//   * pm."IsActive" = true             Oracle 19c has no BOOLEAN; the Oracle view says = 1
//   * DISTINCT ON (...)                a PostgreSQL-only construct with no Oracle equivalent
//   * a pinned 24-column projection and several CTE-shape assertions, all written against the
//     PostgreSQL text
//
// Rewriting each of those by hand until the suite went green would pin whatever spelling happened to
// make it pass, which is not the same thing as pinning a verified contract — so it is not done here.
//
// What IS kept is the part that does the real work on either dialect: the view this chain's
// migration creates, compared byte for byte against a committed artifact and a pinned hash, both
// regenerated from the ORACLE migration. It fails the moment a migration changes the view without
// the artifact being updated deliberately, which is the entire purpose of a golden master.
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CMIBills.MerchantConfiguration.Migrations.Oracle;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class TerminalConfigurationViewGoldenMasterTests
    {
        // Regenerated from 20260914130000_AddSoftPosMerchantCodeToTerminalConfigView (Oracle).
        private const string GoldenSha256 = "c50eed5211d9bf5013cbe5e2df9137acbc14761128f35ee9018bc7cf9459939a";
        private const int GoldenByteLength = 11816;
        private const int GoldenLineCount = 492;

        /// <summary>
        /// The live CREATE VIEW text, taken from the migration itself rather than from a copy, by
        /// replaying Up() into its SQL operations. This is the LAST migration that (re)defines the
        /// view on this chain — update the artifact and the constants when another one does.
        /// </summary>
        private static string LiveViewSql()
        {
            var migration = new ThemeNearestWinsPdvThenOperator();

            var sqlOperations = migration.UpOperations.OfType<SqlOperation>().ToList();
            sqlOperations.Count.ShouldBe(1, "the view migration should emit exactly one SQL operation");

            return Normalize(sqlOperations[0].Sql);
        }

        private static string GoldenArtifactSql()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "GoldenMaster", "vw_terminal_configuration2.golden.sql");
            File.Exists(path).ShouldBeTrue($"golden artifact missing at {path}");

            // Git may hand the file back with CRLF and/or a trailing newline depending on checkout
            // settings; neither is part of the contract.
            return Normalize(File.ReadAllText(path));
        }

        private static string Normalize(string sql)
            => sql.Replace("\r\n", "\n").Replace("\r", "\n").TrimEnd('\n');

        private static string Sha256Hex(string value)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

        [Fact]
        public void ViewSql_MatchesTheCommittedGoldenArtifactByteForByte()
        {
            LiveViewSql().ShouldBe(GoldenArtifactSql());
        }

        [Fact]
        public void ViewSql_MatchesThePinnedSha256AndSize()
        {
            var sql = LiveViewSql();

            Sha256Hex(sql).ShouldBe(GoldenSha256,
                "the view text changed — regenerate the artifact and re-pin these constants ON PURPOSE");
            Encoding.UTF8.GetByteCount(sql).ShouldBe(GoldenByteLength);
            (sql.Count(c => c == '\n') + 1).ShouldBe(GoldenLineCount);
        }

        /// <summary>
        /// The one column this chain's migration exists to add. Asserted by NAME rather than by
        /// surrounding text, so it survives any dialect-level reformatting of the view.
        /// </summary>
        [Fact]
        public void ViewSql_ProjectsTheSoftPosMerchantCode()
        {
            LiveViewSql().Contains("softpos_merchant_code").ShouldBeTrue(
                "the SoftPOS merchant code must reach the terminal configuration payload");
        }
    }
}
