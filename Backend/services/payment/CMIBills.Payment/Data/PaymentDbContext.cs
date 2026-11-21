using CMIBills.Payment.ActorPaymentModes;
using CMIBills.Payment.PaymentModes;
using CMIBills.Payment.ActorPaymentMethods;
using CMIBills.Payment.Entities.Authorization;
using CMIBills.Payment.Entities.Reconciliations;
using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Refunds;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace CMIBills.Payment.Data;

[ConnectionStringName(DatabaseName)]
public class PaymentDbContext :
    AbpDbContext<PaymentDbContext>,
    IHasEventInbox,
    IHasEventOutbox
{
    public DbSet<ActorPaymentMode> ActorPaymentModes { get; set; } = null!;
    public DbSet<PaymentMode> PaymentModes { get; set; } = null!;

    public DbSet<Refund> Refunds { get; set; } = null!;
    public DbSet<ActorPaymentMethod> ActorPaymentMethods { get; set; } = null!;
    public DbSet<CMIBills.Payment.Payments.Payment> Payments { get; set; } = null!;
    public DbSet<Receipt> Receipts { get; set; } = null!;
    public DbSet<PaymentMethod> PaymentMethods { get; set; } = null!;
    public DbSet<TimeoutConfig> TimeoutConfigs { get; set; } = null!;
    public DbSet<ReconciliationBatch> ReconciliationBatches { get; set; } = null!;
    public DbSet<ReconciliationItem> ReconciliationItems { get; set; } = null!;

    public const string DbTablePrefix = "";
    public const string DbSchema = null;
    public const string EventDbSchema = "paym";

    public const string DatabaseName = "Payment";

    public DbSet<IncomingEventRecord> IncomingEvents { get; set; }
    public DbSet<OutgoingEventRecord> OutgoingEvents { get; set; }

    public PaymentDbContext(DbContextOptions<PaymentDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        var isOracle = Database.ProviderName?.Contains("Oracle") ?? false;
        var isPostgres = Database.ProviderName?.Contains("Npgsql") ?? false;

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
        builder.Entity<PaymentMethod>(b =>
                {
                    b.ToTable(DbTablePrefix + "PaymentMethods", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(PaymentMethod.TenantId));
                    b.Property(x => x.Name).HasColumnName(nameof(PaymentMethod.Name)).IsRequired().HasMaxLength(PaymentMethodConsts.NameMaxLength);
                    b.Property(x => x.Code).HasColumnName(nameof(PaymentMethod.Code)).IsRequired().HasMaxLength(PaymentMethodConsts.CodeMaxLength);
                    b.Property(x => x.Description).HasColumnName(nameof(PaymentMethod.Description)).IsRequired();
                    b.Property(x => x.Provider).HasColumnName(nameof(PaymentMethod.Provider)).IsRequired().HasMaxLength(PaymentMethodConsts.ProviderMaxLength);
                    b.Property(x => x.IsActive).HasColumnName(nameof(PaymentMethod.IsActive)).IsRequired();
                    b.Property(x => x.MinAmount).HasColumnName(nameof(PaymentMethod.MinAmount)).IsRequired();
                    b.Property(x => x.MaxAmount).HasColumnName(nameof(PaymentMethod.MaxAmount)).IsRequired();
                    b.Property(x => x.TransactionFee).HasColumnName(nameof(PaymentMethod.TransactionFee)).IsRequired();
                    b.Property(x => x.SupportedCurrencies).HasColumnName(nameof(PaymentMethod.SupportedCurrencies)).IsRequired();
                    b.Property(x => x.RequiredFields).HasColumnName(nameof(PaymentMethod.RequiredFields)).IsRequired();
                    b.Property(x => x.Configuration).HasColumnName(nameof(PaymentMethod.Configuration)).IsRequired();
                    b.Property(x => x.ApiEndpoint).HasColumnName(nameof(PaymentMethod.ApiEndpoint)).IsRequired().HasMaxLength(PaymentMethodConsts.ApiEndpointMaxLength);
                    b.Property(x => x.TestMode).HasColumnName(nameof(PaymentMethod.TestMode)).IsRequired();
                    b.Property(x => x.Priority).HasColumnName(nameof(PaymentMethod.Priority)).IsRequired();
                    b.Property(x => x.IconUrl).HasColumnName(nameof(PaymentMethod.IconUrl)).IsRequired().HasMaxLength(PaymentMethodConsts.IconUrlMaxLength);
                });

        builder.Entity<Receipt>(b =>
                {
                    b.ToTable(DbTablePrefix + "Receipts", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(Receipt.TenantId));
                    b.Property(x => x.TransactionId).HasColumnName(nameof(Receipt.TransactionId));
                    b.Property(x => x.ReceiptNumber).HasColumnName(nameof(Receipt.ReceiptNumber)).IsRequired().HasMaxLength(ReceiptConsts.ReceiptNumberMaxLength);
                    b.Property(x => x.Template).HasColumnName(nameof(Receipt.Template)).IsRequired().HasMaxLength(ReceiptConsts.TemplateMaxLength);
                    b.Property(x => x.Data).HasColumnName(nameof(Receipt.Data)).IsRequired();
                    b.Property(x => x.Format).HasColumnName(nameof(Receipt.Format)).IsRequired().HasMaxLength(ReceiptConsts.FormatMaxLength);
                    b.Property(x => x.PrintedAt).HasColumnName(nameof(Receipt.PrintedAt)).IsRequired();
                    b.Property(x => x.ReprintedAt).HasColumnName(nameof(Receipt.ReprintedAt)).IsRequired();
                    b.Property(x => x.IsPrinted).HasColumnName(nameof(Receipt.IsPrinted)).IsRequired();
                    b.Property(x => x.ReprintCount).HasColumnName(nameof(Receipt.ReprintCount)).IsRequired();
                    b.Property(x => x.QrCode).HasColumnName(nameof(Receipt.QrCode)); // nullable: printed TPE tickets have no QR (Oracle stores '' as NULL)
                    b.Property(x => x.DigitalCopy).HasColumnName(nameof(Receipt.DigitalCopy));
                    b.Property(x => x.EmailSent).HasColumnName(nameof(Receipt.EmailSent)).IsRequired();
                    b.Property(x => x.SmsSent).HasColumnName(nameof(Receipt.SmsSent)).IsRequired();
                });

        builder.Entity<CMIBills.Payment.Payments.Payment>(b =>
                {
                    b.ToTable(DbTablePrefix + "Payments", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.TenantId));
                    b.Property(x => x.Reference).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.Reference)).IsRequired();
                    b.Property(x => x.ExternalRef).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.ExternalRef));
                    //b.Property(x => x.PaymentStatus).HasColumnName(nameof(Payment.PaymentStatus));
                    b.Property(x => x.PaymentStatus).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.PaymentStatus)).HasConversion<string>();
                    b.Property(x => x.TotalAmount).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.TotalAmount));
                    b.Property(x => x.Currency).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.Currency));
                    b.Property(x => x.PaymentMethod).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.PaymentMethod));
                    b.Property(x => x.PaymentMode).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.PaymentMode));
                    b.Property(x => x.FailureReason).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.FailureReason));
                    b.Property(x => x.TransactionRef).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.TransactionRef));
                    b.Property(x => x.TerminalRef).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.TerminalRef));
                    b.Property(x => x.TerminalId).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.TerminalId));
                    b.Property(x => x.TransactionId).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.TransactionId));
                    b.Property(x => x.PaymentChannel).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.PaymentChannel));
                    b.Property(x => x.OperatorCode).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.OperatorCode));
                    // new attributes added after the signature changing of the initiate payemnt request  
                    b.Property(x => x.Store).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.Store)).HasMaxLength(50);
                    b.Property(x => x.PdvCode).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.PdvCode)).HasMaxLength(50);
                    b.Property(x => x.CashierId).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.CashierId)).HasMaxLength(50);
                    b.Property(x => x.QrCode).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.QrCode));
                    b.Property(x => x.SerialNumber).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.SerialNumber)).HasMaxLength(50);
                    b.Property(x => x.OrderId).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.OrderId)).HasMaxLength(50);
                    b.Property(x => x.CreancierId).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.CreancierId)).HasMaxLength(50);
                    b.Property(x => x.CreanceId).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.CreanceId)).HasMaxLength(50);

                    b.Property(x => x.RefReglement)
                        .HasColumnName(nameof(CMIBills.Payment.Payments.Payment.RefReglement));
                    b.Property(x => x.CodeReconciliation)
                        .HasColumnName(nameof(CMIBills.Payment.Payments.Payment.CodeReconciliation));
                    b.Property(x => x.IsTotal)
                        .HasColumnName(nameof(CMIBills.Payment.Payments.Payment.IsTotal))
                        .HasDefaultValue(true);

                    // --- Articles as JSONB ---
                    //b.Property(x => x.Articles)
                    //    .HasColumnName(nameof(CMIBills.Payment.Payments.Payment.Articles))
                    //    .HasColumnType("jsonb")
                    //    .HasConversion(
                    //        v => JsonSerializer.Serialize(v, typeof(List<ImpayeParam>), (JsonSerializerOptions?)null), // to database
                    //        v => JsonSerializer.Deserialize<List<ImpayeParam>>(v, (JsonSerializerOptions?)null) ?? new List<ImpayeParam>() // from database
                    //    )
                    //    .HasDefaultValueSql("'[]'::jsonb")
                    //    .IsRequired(false);

                    b.Property(x => x.Articles)
                        .HasColumnName(nameof(CMIBills.Payment.Payments.Payment.Articles))
                        .HasConversion(
                            v => JsonSerializer.Serialize(v, typeof(List<ImpayeParam>), (JsonSerializerOptions?)null), // to database
                            v => JsonSerializer.Deserialize<List<ImpayeParam>>(v, (JsonSerializerOptions?)null) ?? new List<ImpayeParam>() // from database
                        )
                        .IsRequired(false)
                        .HasColumnType(isPostgres ? "jsonb" : "CLOB")
                        .HasDefaultValueSql(isPostgres ? "'[]'::jsonb" : "'[]'");

                    b.Property(x => x.RefTxSysPmt).HasColumnName(nameof(CMIBills.Payment.Payments.Payment.RefTxSysPmt)).HasMaxLength(50);

                    // Reconciliation resolves every element of a remise through
                    // FindByFatouratiTransactionRefAsync (WHERE ExternalRef = @ref). Without this
                    // index that is a sequential scan per element - up to 1000 per remise, on the
                    // same connection pool the live payment API is using.
                    b.HasIndex(x => x.ExternalRef);
                });

        builder.Entity<Refund>(b =>
                {
                    b.ToTable(DbTablePrefix + "Refunds", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(Refund.TenantId));
                    b.Property(x => x.RefundReference).HasColumnName(nameof(Refund.RefundReference)).IsRequired();
                    b.Property(x => x.FatouratiTransactionRef).HasColumnName(nameof(Refund.FatouratiTransactionRef)).IsRequired();
                    b.Property(x => x.PaymentRef).HasColumnName(nameof(Refund.PaymentRef)).IsRequired();
                    b.Property(x => x.PaymentSystemTransactionRef).HasColumnName(nameof(Refund.PaymentSystemTransactionRef));
                    b.Property(x => x.OrderId).HasColumnName(nameof(Refund.OrderId));
                    b.Property(x => x.ChannelCode).HasColumnName(nameof(Refund.ChannelCode));
                    b.Property(x => x.OperatorCode).HasColumnName(nameof(Refund.OperatorCode));
                    b.Property(x => x.SourceId).HasColumnName(nameof(Refund.SourceId));
                    b.Property(x => x.TokenRef).HasColumnName(nameof(Refund.TokenRef));
                    b.Property(x => x.RefundedAmount).HasColumnName(nameof(Refund.RefundedAmount));
                    b.Property(x => x.Currency).HasColumnName(nameof(Refund.Currency));
                    b.Property(x => x.Status).HasColumnName(nameof(Refund.Status));
                    b.Property(x => x.TransactionDate).HasColumnName(nameof(Refund.TransactionDate));
                    b.Property(x => x.IsIntegrityVerified).HasColumnName(nameof(Refund.IsIntegrityVerified));
                    b.Property(x => x.RefundSplit).HasColumnName(nameof(Refund.RefundSplit));
                    b.Property(x => x.Metadata).HasColumnName(nameof(Refund.Metadata));

                    // A Fatourati transaction reference is globally unique by nature (Fatourati
                    // assigns it, it is not scoped per tenant), so a single-column unique index is
                    // the right guarantee. It also makes the refund notify endpoint idempotent: a
                    // concurrent duplicate delivery loses on the index. EF-managed, so it works
                    // identically on PostgreSQL and Oracle with no provider-specific SQL.
                    b.HasIndex(x => x.FatouratiTransactionRef).IsUnique();
                });

        builder.Entity<ReconciliationBatch>(b =>
                {
                    b.ToTable(DbTablePrefix + "ReconciliationBatches", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(ReconciliationBatch.TenantId));
                    b.Property(x => x.ReceivedAt).HasColumnName(nameof(ReconciliationBatch.ReceivedAt)).IsRequired();
                    b.Property(x => x.BusinessDate).HasColumnName(nameof(ReconciliationBatch.BusinessDate));
                    b.Property(x => x.ClientBatchRef).HasColumnName(nameof(ReconciliationBatch.ClientBatchRef));
                    // Stored by name, like Payment.PaymentStatus: a reordered enum must not silently
                    // reinterpret existing rows.
                    b.Property(x => x.State).HasColumnName(nameof(ReconciliationBatch.State)).HasConversion<string>().IsRequired();
                    b.Property(x => x.Total).HasColumnName(nameof(ReconciliationBatch.Total)).IsRequired();
                    b.Property(x => x.Processed).HasColumnName(nameof(ReconciliationBatch.Processed)).IsRequired();
                    b.Property(x => x.Accepted).HasColumnName(nameof(ReconciliationBatch.Accepted)).IsRequired();
                    b.Property(x => x.Rejected).HasColumnName(nameof(ReconciliationBatch.Rejected)).IsRequired();
                    b.Property(x => x.StartedAt).HasColumnName(nameof(ReconciliationBatch.StartedAt));
                    b.Property(x => x.CompletedAt).HasColumnName(nameof(ReconciliationBatch.CompletedAt));

                    b.HasIndex(x => x.BusinessDate);
                    b.HasIndex(x => x.State);
                    b.HasIndex(x => x.ReceivedAt);
                });

        builder.Entity<ReconciliationItem>(b =>
                {
                    b.ToTable(DbTablePrefix + "ReconciliationItems", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(ReconciliationItem.TenantId));
                    b.Property(x => x.BatchId).HasColumnName(nameof(ReconciliationItem.BatchId)).IsRequired();
                    b.Property(x => x.FatouratiTransactionNumber).HasColumnName(nameof(ReconciliationItem.FatouratiTransactionNumber)).IsRequired();
                    b.Property(x => x.StatutTx).HasColumnName(nameof(ReconciliationItem.StatutTx)).IsRequired();
                    b.Property(x => x.Reason).HasColumnName(nameof(ReconciliationItem.Reason));
                    b.Property(x => x.Amount).HasColumnName(nameof(ReconciliationItem.Amount));
                    b.Property(x => x.TransactionDate).HasColumnName(nameof(ReconciliationItem.TransactionDate));
                    b.Property(x => x.PaymentSystemTransactionNumber).HasColumnName(nameof(ReconciliationItem.PaymentSystemTransactionNumber));
                    b.Property(x => x.ExtraData).HasColumnName(nameof(ReconciliationItem.ExtraData));
                    b.Property(x => x.Accepted).HasColumnName(nameof(ReconciliationItem.Accepted)).IsRequired();
                    b.Property(x => x.PreviousStatus).HasColumnName(nameof(ReconciliationItem.PreviousStatus)).HasConversion<string>();
                    b.Property(x => x.NewStatus).HasColumnName(nameof(ReconciliationItem.NewStatus)).HasConversion<string>();
                    b.Property(x => x.ErrorMessage).HasColumnName(nameof(ReconciliationItem.ErrorMessage));
                    b.Property(x => x.ProcessedAt).HasColumnName(nameof(ReconciliationItem.ProcessedAt));

                    // No FK to ReconciliationBatch on purpose: the elements are a separate aggregate
                    // so that each one can be applied in its own transaction.
                    b.HasIndex(x => x.BatchId);
                    b.HasIndex(x => x.FatouratiTransactionNumber);
                });

        builder.Entity<ActorPaymentMethod>(b =>
                {
                    b.ToTable(DbTablePrefix + "ActorPaymentMethods", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(ActorPaymentMethod.TenantId));
                    b.Property(x => x.ActorId).HasColumnName(nameof(ActorPaymentMethod.ActorId));
                    b.Property(x => x.PaymentMethodId).HasColumnName(nameof(ActorPaymentMethod.PaymentMethodId));
                    b.Property(x => x.IsEnabled).HasColumnName(nameof(ActorPaymentMethod.IsEnabled));
                    b.Property(x => x.Configuration).HasColumnName(nameof(ActorPaymentMethod.Configuration));
                    b.Property(x => x.FeesOverride).HasColumnName(nameof(ActorPaymentMethod.FeesOverride));
                    b.Property(x => x.LimitsOverride).HasColumnName(nameof(ActorPaymentMethod.LimitsOverride));
                    b.Property(x => x.SupportedPaymentFlows).HasColumnName(nameof(ActorPaymentMethod.SupportedPaymentFlows));
                });

        builder.Entity<TimeoutConfig>(b =>
                {
                    b.ToTable(DbTablePrefix + "TimeoutConfigs", DbSchema);

                    b.ConfigureByConvention();

                    b.Property(x => x.Code).IsRequired().HasMaxLength(128);
                    b.Property(x => x.ActorType).HasConversion<string>().HasMaxLength(64);
                    b.Property(x => x.AsyncStepDelaysJson).IsRequired();

                    b.HasIndex(x => new { x.ActorType, x.ActorId });
                    b.HasIndex(x => x.IsDefault);
                    b.HasIndex(x => x.IsEnabled);
                });
        builder.Entity<PaymentMode>(b =>
                {
                    b.ToTable(DbTablePrefix + "PaymentModes", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(PaymentMode.TenantId));
                    b.Property(x => x.Code).HasColumnName(nameof(PaymentMode.Code)).IsRequired();
                    b.Property(x => x.Name).HasColumnName(nameof(PaymentMode.Name));
                    b.Property(x => x.Description).HasColumnName(nameof(PaymentMode.Description));
                    b.Property(x => x.IsActive).HasColumnName(nameof(PaymentMode.IsActive));
                });
        builder.Entity<ActorPaymentMode>(b =>
                {
                    b.ToTable(DbTablePrefix + "ActorPaymentModes", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(ActorPaymentMode.TenantId));
                    b.Property(x => x.ActorId).HasColumnName(nameof(ActorPaymentMode.ActorId));
                    b.Property(x => x.PaymentModeId).HasColumnName(nameof(ActorPaymentMode.PaymentModeId));
                    b.Property(x => x.IsEnabled).HasColumnName(nameof(ActorPaymentMode.IsEnabled));
                    b.Property(x => x.ActorType).HasColumnName(nameof(ActorPaymentMode.ActorType));
                    b.Property(x => x.ActorTypeId).HasColumnName(nameof(ActorPaymentMode.ActorTypeId));
                    b.Property(x => x.AuthRequirement).HasColumnName(nameof(ActorPaymentMode.AuthRequirement));
                });

        // Read-only, keyless projections over the shared "Terminals" / "PointsOfServices" tables (owned by
        // POSAuthentication / MerchantConfiguration, co-located in the same PostgreSQL database). Excluded
        // from migrations — Payment does NOT own or manage these tables. Used only to resolve an actor's
        // hierarchy for actor-scoping (W4). Column names copied verbatim from MerchantConfiguration's mapping.
        builder.Entity<TerminalHierarchyRef>(b =>
                {
                    b.ToTable(DbTablePrefix + "Terminals", DbSchema);
                    b.HasNoKey();
                    b.Metadata.SetIsTableExcludedFromMigrations(true);
                    b.Property(x => x.Id).HasColumnName(nameof(TerminalHierarchyRef.Id));
                    b.Property(x => x.ActorId).HasColumnName(nameof(TerminalHierarchyRef.ActorId));
                    b.Property(x => x.PdvId).HasColumnName(nameof(TerminalHierarchyRef.PdvId));
                    b.Property(x => x.ParentActorId).HasColumnName(nameof(TerminalHierarchyRef.ParentActorId));
                    b.Property(x => x.ParentTerminalId).HasColumnName(nameof(TerminalHierarchyRef.ParentTerminalId));
                    b.Property(x => x.IsDeleted).HasColumnName(nameof(TerminalHierarchyRef.IsDeleted));
                });

        builder.Entity<PointsOfServiceRef>(b =>
                {
                    b.ToTable(DbTablePrefix + "PointsOfServices", DbSchema);
                    b.HasNoKey();
                    b.Metadata.SetIsTableExcludedFromMigrations(true);
                    b.Property(x => x.ActorId).HasColumnName(nameof(PointsOfServiceRef.ActorId));
                    b.Property(x => x.ParentActorId).HasColumnName(nameof(PointsOfServiceRef.ParentActorId));
                });
    }
}