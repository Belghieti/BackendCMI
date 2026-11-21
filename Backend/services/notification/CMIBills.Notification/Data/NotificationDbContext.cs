using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace CMIBills.Notification.Data;

[ConnectionStringName(DatabaseName)]
public class NotificationDbContext :
    AbpDbContext<NotificationDbContext>,
    IHasEventInbox,
    IHasEventOutbox
{
    public const string DbTablePrefix = "";
    public const string DbSchema = null;
    public const string EventDbSchema = "notif";

    public const string DatabaseName = "Notification";

    public DbSet<IncomingEventRecord> IncomingEvents { get; set; }
    public DbSet<OutgoingEventRecord> OutgoingEvents { get; set; }
    public DbSet<UserNotificationSettings> UserNotificationSettings { get; set; }
    public DbSet<NotificationAck> NotificationAcks { get; set; }

    public NotificationDbContext(DbContextOptions<NotificationDbContext> options)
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

        builder.Entity<UserNotificationSettings>(b =>
        {
            b.ToTable("UserNotificationSettings");
            b.ConfigureByConvention();
            b.Property(x => x.UserId).IsRequired().HasMaxLength(128);
            b.Property(x => x.NtfyUri).IsRequired().HasMaxLength(500);
            b.Property(x => x.IsActive).IsRequired();

            b.HasIndex(x => x.UserId).IsUnique();
        });

        builder.Entity<NotificationAck>(b =>
        {
            b.ToTable("NotificationAcks");
            b.ConfigureByConvention();
            b.Property(x => x.AckId).IsRequired().HasMaxLength(128);
            b.Property(x => x.Status).IsRequired().HasMaxLength(50);
            b.Property(x => x.MobileStatus).IsRequired().HasMaxLength(50);
            b.Property(x => x.Title).IsRequired().HasMaxLength(200);
            b.Property(x => x.Message).IsRequired().HasMaxLength(10000);
            b.Property(x => x.UserId).IsRequired().HasMaxLength(100);
            b.Property(x => x.ErrorMessage).HasMaxLength(1000);
            b.Property(x => x.ErrorCode).HasMaxLength(100);

            b.HasIndex(x => x.AckId).IsUnique();
            b.HasIndex(x => x.UserId);
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.CreatedAt);
            b.HasIndex(x => x.ExpiresAt);
            b.HasIndex(x => x.IsExpired);
        });
    }
}