using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.FileManagement.EntityFrameworkCore;
using Volo.FileManagement.Directories;
using Volo.FileManagement.Files;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace CMIBills.FileManagementService.Data;

[ConnectionStringName(DatabaseName)]
[ReplaceDbContext(typeof(IFileManagementDbContext))]
public class FileManagementServiceDbContext :
    AbpDbContext<FileManagementServiceDbContext>,
    IFileManagementDbContext,
    IHasEventInbox,
    IHasEventOutbox
{
    public const string DbTablePrefix = "";
    public const string DbSchema = null;
    public const string EventDbSchema = "filemanag";

    public const string DatabaseName = "FileManagementService";
    
    public DbSet<IncomingEventRecord> IncomingEvents { get; set; }
    public DbSet<OutgoingEventRecord> OutgoingEvents { get; set; }

    public DbSet<DirectoryDescriptor> DirectoryDescriptions { get; set; }
    public DbSet<FileDescriptor> FileDescriptions { get; set; }

    public FileManagementServiceDbContext(DbContextOptions<FileManagementServiceDbContext> options) 
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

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

        //builder.ConfigureEventInbox();
        //builder.ConfigureEventOutbox();
        builder.ConfigureFileManagement();
    }
}