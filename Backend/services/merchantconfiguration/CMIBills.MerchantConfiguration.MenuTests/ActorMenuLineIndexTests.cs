using System;
using CMIBills.MerchantConfiguration.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    /// <summary>
    /// Review A1 — the ActorMenuLines unique index is FILTERED on IsDeleted = false, so a soft-deleted
    /// override can be re-created for the same (ActorId, MenuLineId) without a 23505 unique violation,
    /// while uniqueness is still enforced among LIVE rows. Proven at the DB level on SQLite (which, like
    /// PostgreSQL, supports partial unique indexes) by building the real DbContext model.
    /// </summary>
    public class ActorMenuLineIndexTests : IDisposable
    {
        private readonly SqliteConnection _connection;

        public ActorMenuLineIndexTests()
        {
            _connection = new SqliteConnection("DataSource=:memory:");
            _connection.Open();

            var options = new DbContextOptionsBuilder<MerchantConfigurationDbContext>()
                .UseSqlite(_connection)
                .Options;

            using var context = new MerchantConfigurationDbContext(options);
            context.Database.GetService<IRelationalDatabaseCreator>().CreateTables();
        }

        [Fact]
        public void Soft_deleted_override_can_be_recreated_but_live_duplicate_is_rejected()
        {
            var actorId = Guid.NewGuid();
            const int menuLineId = 1;

            // 1) live row A -> OK
            Insert(Guid.NewGuid(), actorId, menuLineId, isDeleted: false);

            // 2) a second LIVE row for the same pair -> unique violation (uniqueness enforced among live)
            Should.Throw<SqliteException>(() => Insert(Guid.NewGuid(), actorId, menuLineId, isDeleted: false));

            // 3) soft-delete A, then re-create the same pair as a new live row -> OK (the A1 fix).
            SoftDeleteAll(actorId, menuLineId);
            Should.NotThrow(() => Insert(Guid.NewGuid(), actorId, menuLineId, isDeleted: false));

            // Sanity: exactly one LIVE row now exists for the pair.
            LiveCount(actorId, menuLineId).ShouldBe(1);
        }

        private void Insert(Guid id, Guid actorId, int menuLineId, bool isDeleted)
        {
            using var cmd = _connection.CreateCommand();
            cmd.CommandText =
                "INSERT INTO \"ActorMenuLines\" " +
                "(\"Id\",\"ExtraProperties\",\"ConcurrencyStamp\",\"CreationTime\",\"IsDeleted\",\"ActorId\",\"MenuLineId\",\"IsEnabled\",\"ActorType\") " +
                "VALUES (@id,'{}',@stamp,@creation,@deleted,@actor,@line,0,3)";
            cmd.Parameters.AddWithValue("@id", id.ToString());
            cmd.Parameters.AddWithValue("@stamp", Guid.NewGuid().ToString("N"));
            cmd.Parameters.AddWithValue("@creation", "2026-01-01 00:00:00");
            cmd.Parameters.AddWithValue("@deleted", isDeleted ? 1 : 0);
            cmd.Parameters.AddWithValue("@actor", actorId.ToString());
            cmd.Parameters.AddWithValue("@line", menuLineId);
            cmd.ExecuteNonQuery();
        }

        private void SoftDeleteAll(Guid actorId, int menuLineId)
        {
            using var cmd = _connection.CreateCommand();
            cmd.CommandText =
                "UPDATE \"ActorMenuLines\" SET \"IsDeleted\" = 1 WHERE \"ActorId\" = @actor AND \"MenuLineId\" = @line";
            cmd.Parameters.AddWithValue("@actor", actorId.ToString());
            cmd.Parameters.AddWithValue("@line", menuLineId);
            cmd.ExecuteNonQuery();
        }

        private long LiveCount(Guid actorId, int menuLineId)
        {
            using var cmd = _connection.CreateCommand();
            cmd.CommandText =
                "SELECT COUNT(*) FROM \"ActorMenuLines\" WHERE \"ActorId\" = @actor AND \"MenuLineId\" = @line AND \"IsDeleted\" = 0";
            cmd.Parameters.AddWithValue("@actor", actorId.ToString());
            cmd.Parameters.AddWithValue("@line", menuLineId);
            return (long)cmd.ExecuteScalar()!;
        }

        public void Dispose()
        {
            _connection.Dispose();
        }
    }
}
