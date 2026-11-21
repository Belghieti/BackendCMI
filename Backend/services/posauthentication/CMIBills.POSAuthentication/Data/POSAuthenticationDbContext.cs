using CMIBills.POSAuthentication.Terminals;
using CMIBills.POSAuthentication.AuthChallenges;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace CMIBills.POSAuthentication.Data;

[ConnectionStringName(DatabaseName)]
public class POSAuthenticationDbContext :
    AbpDbContext<POSAuthenticationDbContext>,
    IHasEventInbox,
    IHasEventOutbox
{
    public DbSet<Terminal> Terminals { get; set; } = null!;
    public DbSet<AuthChallenge> AuthChallenges { get; set; } = null!;
    public const string DbTablePrefix = "";
    public const string DbSchema = null;
    public const string EventDbSchema = "posauth";

    public const string DatabaseName = "POSAuthentication";

    public DbSet<IncomingEventRecord> IncomingEvents { get; set; }
    public DbSet<OutgoingEventRecord> OutgoingEvents { get; set; }

    public POSAuthenticationDbContext(DbContextOptions<POSAuthenticationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        //builder.ConfigureEventInbox();
        //builder.ConfigureEventOutbox();

        builder.Entity<IncomingEventRecord>(b =>
        {
            b.ToTable($"{EventDbSchema}_EventInbox");
            b.ConfigureByConvention();
            b.Property(x => x.EventName).IsRequired().HasMaxLength(IncomingEventRecord.MaxEventNameLength);
            b.Property(x => x.EventData).IsRequired();

            b.HasIndex(x => new { x.Processed, x.CreationTime });
            b.HasIndex(x => x.MessageId);
        });
        builder.Entity<OutgoingEventRecord>(b =>
        {
            b.ToTable($"{EventDbSchema}_EventOutbox");
            b.ConfigureByConvention();
            b.Property(x => x.EventName).IsRequired().HasMaxLength(OutgoingEventRecord.MaxEventNameLength);
            b.Property(x => x.EventData).IsRequired();

            b.HasIndex(x => x.CreationTime);
        });
        builder.Entity<AuthChallenge>(b =>
                {
                    b.ToTable(DbTablePrefix + "AuthChallenges", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(AuthChallenge.TenantId));
                    b.Property(x => x.TerminalId).HasColumnName(nameof(AuthChallenge.TerminalId));
                    b.Property(x => x.ChallengeType).HasColumnName(nameof(AuthChallenge.ChallengeType)).IsRequired().HasMaxLength(AuthChallengeConsts.ChallengeTypeMaxLength);
                    b.Property(x => x.ChallengeData).HasColumnName(nameof(AuthChallenge.ChallengeData)).IsRequired();
                    b.Property(x => x.ResponseData).HasColumnName(nameof(AuthChallenge.ResponseData)).IsRequired();
                    b.Property(x => x.Status).HasColumnName(nameof(AuthChallenge.Status)).IsRequired().HasMaxLength(AuthChallengeConsts.StatusMaxLength);
                    b.Property(x => x.ExpiresAt).HasColumnName(nameof(AuthChallenge.ExpiresAt)).IsRequired();
                });

        builder.Entity<Terminal>(b =>
                {
                    b.ToTable(DbTablePrefix + "Terminals", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(Terminal.TenantId));
                    b.Property(x => x.ActorId).HasColumnName(nameof(Terminal.ActorId));
                    // MULTI-MERCHANT (S2.2): PdvId and ParentTerminalId together derive Terminal.Role.
                    // Both are optional here; the pairing rules are enforced by the CHECK constraint
                    // installed in 20260822090000_AddTerminalParentTerminalId, which is also the only
                    // place the FK and the two partial/function-based unique indexes can be written
                    // for PostgreSQL and Oracle at once. Deliberately no navigation property: EF would
                    // generate an index for the relationship and change the shape of the model.
                    b.Property(x => x.PdvId).HasColumnName(nameof(Terminal.PdvId)).IsRequired(false);
                    b.Property(x => x.ParentTerminalId).HasColumnName(nameof(Terminal.ParentTerminalId)).IsRequired(false);
                    b.Property(x => x.TerminalBrandId).HasColumnName(nameof(Terminal.TerminalBrandId));
                    b.Property(x => x.TerminalModelId).HasColumnName(nameof(Terminal.TerminalModelId));
                    b.Property(x => x.TerminalOsId).HasColumnName(nameof(Terminal.TerminalOsId));
                    b.Property(x => x.TerminalTypeId).HasColumnName(nameof(Terminal.TerminalTypeId));
                    b.Property(x => x.TerminalCapacityId).HasColumnName(nameof(Terminal.TerminalCapacityId));
                    b.Property(x => x.TerminalStatusId).HasColumnName(nameof(Terminal.TerminalStatusId));
                    b.Property(x => x.SerialNumber).HasColumnName(nameof(Terminal.SerialNumber)).IsRequired().HasMaxLength(TerminalConsts.SerialNumberMaxLength);
                    b.Property(x => x.MacAddress).HasColumnName(nameof(Terminal.MacAddress)).HasMaxLength(TerminalConsts.MacAddressMaxLength);
                    b.Property(x => x.IpAddress).HasColumnName(nameof(Terminal.IpAddress)).HasMaxLength(TerminalConsts.IpAddressMaxLength);
                    b.Property(x => x.InstallationDate).HasColumnName(nameof(Terminal.InstallationDate)).IsRequired();
                    b.Property(x => x.LastActivity).HasColumnName(nameof(Terminal.LastActivity)).IsRequired();
                    b.Property(x => x.BatteryLevel).HasColumnName(nameof(Terminal.BatteryLevel)).IsRequired();
                    b.Property(x => x.SignalStrength).HasColumnName(nameof(Terminal.SignalStrength)).IsRequired();
                    b.Property(x => x.Temperature).HasColumnName(nameof(Terminal.Temperature)).IsRequired();
                    b.Property(x => x.Uptime).HasColumnName(nameof(Terminal.Uptime)).IsRequired();
                    b.Property(x => x.LastRebootTime).HasColumnName(nameof(Terminal.LastRebootTime)).IsRequired();
                    b.Property(x => x.ConfigurationHash).HasColumnName(nameof(Terminal.ConfigurationHash)).IsRequired(false).HasMaxLength(TerminalConsts.ConfigurationHashMaxLength);
                    b.Property(x => x.Imprint).HasColumnName(nameof(Terminal.Imprint)).IsRequired(false);
                    b.Property(x => x.PublicKey).HasColumnName(nameof(Terminal.PublicKey)).IsRequired(false);
                    b.Property(x => x.ParentActorId).HasColumnName(nameof(Terminal.ParentActorId));
                    b.Property(x => x.PushModeActive)
                        .HasDefaultValue(false)
                        .IsRequired();
                    b.Property(x => x.ExtractiveModeActive)
                        .HasDefaultValue(false)
                        .IsRequired();
                    b.Property(x => x.DeclarativeModeActive)
                        .HasDefaultValue(false)
                        .IsRequired();
                    b.Property(x => x.IsSoftPos)
                        .HasDefaultValue(false)
                        .IsRequired();

                    b.Property(x => x.ExternalTerminalId)
                        .HasColumnName(nameof(Terminal.ExternalTerminalId))
                        .IsRequired();

                    b.Property(x => x.BillGroupId)
                        .HasColumnName(nameof(Terminal.BillGroupId))
                        .IsRequired(false);
                });
    }
}