using CMIBills.Creances.Bills;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace CMIBills.Creances.Data;

[ConnectionStringName(DatabaseName)]
public class CreancesDbContext :
    AbpDbContext<CreancesDbContext>,
    IHasEventInbox,
    IHasEventOutbox
{
    public DbSet<Bill> Bills { get; set; } = null!;
    public const string DbTablePrefix = "";
    public const string DbSchema = null;
    public const string EventDbSchema = "creanc";

    public const string DatabaseName = "Creances";

    public DbSet<IncomingEventRecord> IncomingEvents { get; set; }
    public DbSet<OutgoingEventRecord> OutgoingEvents { get; set; }

    public CreancesDbContext(DbContextOptions<CreancesDbContext> options)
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
        builder.Entity<Bill>(b =>
                {
                    b.ToTable(DbTablePrefix + "Bills", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(Bill.TenantId));
                    b.Property(x => x.BillerId).HasColumnName(nameof(Bill.BillerId));
                    b.Property(x => x.Reference).HasColumnName(nameof(Bill.Reference)).IsRequired().HasMaxLength(BillConsts.ReferenceMaxLength);
                    b.Property(x => x.ExternalReference).HasColumnName(nameof(Bill.ExternalReference)).IsRequired().HasMaxLength(BillConsts.ExternalReferenceMaxLength);
                    b.Property(x => x.Name).HasColumnName(nameof(Bill.Name)).IsRequired().HasMaxLength(BillConsts.NameMaxLength);
                    b.Property(x => x.Description).HasColumnName(nameof(Bill.Description)).IsRequired();
                    b.Property(x => x.Category).HasColumnName(nameof(Bill.Category)).IsRequired().HasMaxLength(BillConsts.CategoryMaxLength);
                    b.Property(x => x.Currency).HasColumnName(nameof(Bill.Currency)).IsRequired().HasMaxLength(BillConsts.CurrencyMaxLength);
                    b.Property(x => x.Priority).HasColumnName(nameof(Bill.Priority)).IsRequired().HasMaxLength(BillConsts.PriorityMaxLength);
                    b.Property(x => x.Status).HasColumnName(nameof(Bill.Status)).IsRequired().HasMaxLength(BillConsts.StatusMaxLength);
                    b.Property(x => x.FtouratiId).HasColumnName(nameof(Bill.FtouratiId)).IsRequired().HasMaxLength(BillConsts.FtouratiIdMaxLength);
                    b.Property(x => x.SyncDate).HasColumnName(nameof(Bill.SyncDate)).IsRequired();
                    b.Property(x => x.IsActive).HasColumnName(nameof(Bill.IsActive)).IsRequired();
                    b.Property(x => x.Notes).HasColumnName(nameof(Bill.Notes)).IsRequired();
                });
    }
}