using CMIBills.MerchantConfiguration.UserActorAssignments;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.ActorMenuLines;
using CMIBills.MerchantConfiguration.ActorPaymentMethods;
using CMIBills.MerchantConfiguration.Entities.Terminals;
using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.ActorRelationTypes;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.BillGroups;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.Entities.Views;
using CMIBills.MerchantConfiguration.FatouratiSystemKeys;
using CMIBills.MerchantConfiguration.FormLines;
using CMIBills.MerchantConfiguration.Forms;
using CMIBills.MerchantConfiguration.OperatorBillers;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.TerminalBrands;
using CMIBills.MerchantConfiguration.TerminalCapacities;
using CMIBills.MerchantConfiguration.TerminalModels;
using CMIBills.MerchantConfiguration.TerminalOperatingSystems;
using CMIBills.MerchantConfiguration.TerminalStatuses;
using CMIBills.MerchantConfiguration.TerminalTypes;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.EntityFrameworkCore.Modeling;

namespace CMIBills.MerchantConfiguration.Data;

[ConnectionStringName(DatabaseName)]
public class MerchantConfigurationDbContext :
    AbpDbContext<MerchantConfigurationDbContext>,
    IHasEventInbox,
    IHasEventOutbox
{
    public DbSet<UserActorAssignment> UserActorAssignments { get; set; } = null!;
    public DbSet<FatouratiSystemKey> FatouratiSystemKeys { get; set; } = null!;
    public DbSet<MenuLine> MenuLines { get; set; } = null!;
    public DbSet<ActorMenuLine> ActorMenuLines { get; set; } = null!;
    public DbSet<TerminalConfigurationView> TerminalConfigurationViews { get; set; } = null!;
    // Read-only, keyless projection over the shared "Terminals" table (owned by POSAuthentication,
    // co-located in the same DB). Excluded from migrations; see OnModelCreating.
    public DbSet<TerminalHierarchyRef> TerminalHierarchyRefs { get; set; } = null!;
    public DbSet<FormLine> FormLines { get; set; } = null!;
    public DbSet<Form> Forms { get; set; } = null!;
    public DbSet<BillGroup> BillGroups { get; set; } = null!;
    public DbSet<Bill> Bills { get; set; } = null!;
    public DbSet<ActorRelation> ActorRelations { get; set; } = null!;
    public DbSet<ActorRelationType> ActorRelationTypes { get; set; } = null!;
    public DbSet<ActorPaymentMethod> ActorPaymentMethods { get; set; } = null!;
    public DbSet<OperatorBiller> OperatorBillers { get; set; } = null!;
    public DbSet<TerminalCapacity> TerminalCapacities { get; set; } = null!;
    public DbSet<TerminalType> TerminalTypes { get; set; } = null!;
    public DbSet<TerminalOperatingSystem> TerminalOperatingSystems { get; set; } = null!;
    public DbSet<TerminalModel> TerminalModels { get; set; } = null!;
    public DbSet<TerminalBrand> TerminalBrands { get; set; } = null!;
    public DbSet<PointsOfService> PointsOfServices { get; set; } = null!;
    public DbSet<Operator> Operators { get; set; } = null!;
    public DbSet<Biller> Billers { get; set; } = null!;
    public DbSet<Actor> Actors { get; set; } = null!;
    public DbSet<TerminalStatus> TerminalStatuses { get; set; } = null!;
    public DbSet<OperatorType> OperatorTypes { get; set; } = null!;
    public DbSet<ActorType> ActorTypes { get; set; } = null!;
    public DbSet<PdvType> PdvTypes { get; set; } = null!;
    public const string DbTablePrefix = "";
    public const string DbSchema = null;
    public const string EventDbSchema = "merchconf";

    public const string DatabaseName = "MerchantConfiguration";

    public DbSet<IncomingEventRecord> IncomingEvents { get; set; }
    public DbSet<OutgoingEventRecord> OutgoingEvents { get; set; }

    public MerchantConfigurationDbContext(DbContextOptions<MerchantConfigurationDbContext> options)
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

        builder.Entity<Actor>(b =>
                {
                    b.ToTable(DbTablePrefix + "Actors", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(Actor.TenantId));
                    b.Property(x => x.Name).HasColumnName(nameof(Actor.Name)).IsRequired().HasMaxLength(ActorConsts.NameMaxLength);
                    b.Property(x => x.Code).HasColumnName(nameof(Actor.Code)).IsRequired().HasMaxLength(ActorConsts.CodeMaxLength);
                    b.Property(x => x.Description).HasColumnName(nameof(Actor.Description)).IsRequired();
                    b.Property(x => x.IsActive).HasColumnName(nameof(Actor.IsActive)).IsRequired();
                    b.Property(x => x.ActorTypeId).HasColumnName(nameof(Actor.ActorTypeId));
                });
        builder.Entity<ActorType>(b =>
                {
                    b.ToTable(DbTablePrefix + "ActorTypes", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(ActorType.TenantId));
                    b.Property(x => x.Code).HasColumnName(nameof(ActorType.Code)).IsRequired().HasMaxLength(ActorTypeConsts.CodeMaxLength);
                    b.Property(x => x.Label).HasColumnName(nameof(ActorType.Label)).IsRequired().HasMaxLength(ActorTypeConsts.LabelMaxLength);
                    b.Property(x => x.Description).HasColumnName(nameof(ActorType.Description)).IsRequired();
                    b.Property(x => x.IsActive).HasColumnName(nameof(ActorType.IsActive)).IsRequired();
                });

        builder.Entity<OperatorBiller>(b =>
                {
                    b.ToTable(DbTablePrefix + "OperatorBillers", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(OperatorBiller.TenantId));
                    b.Property(x => x.OperatorId).HasColumnName(nameof(OperatorBiller.OperatorId));
                    b.Property(x => x.BillerId).HasColumnName(nameof(OperatorBiller.BillerId));
                    b.Property(x => x.RelationshipType).HasColumnName(nameof(OperatorBiller.RelationshipType)).IsRequired().HasMaxLength(OperatorBillerConsts.RelationshipTypeMaxLength);
                    b.Property(x => x.StartDate).HasColumnName(nameof(OperatorBiller.StartDate)).IsRequired();
                    b.Property(x => x.EndDate).HasColumnName(nameof(OperatorBiller.EndDate)).IsRequired();
                    b.Property(x => x.IsActive).HasColumnName(nameof(OperatorBiller.IsActive)).IsRequired();
                });
        builder.Entity<OperatorType>(b =>
                {
                    b.ToTable(DbTablePrefix + "OperatorTypes", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(OperatorType.TenantId));
                    b.Property(x => x.Code).HasColumnName(nameof(OperatorType.Code)).IsRequired().HasMaxLength(OperatorTypeConsts.CodeMaxLength);
                    b.Property(x => x.Label).HasColumnName(nameof(OperatorType.Label)).IsRequired().HasMaxLength(OperatorTypeConsts.LabelMaxLength);
                    b.Property(x => x.Description).HasColumnName(nameof(OperatorType.Description)).IsRequired();
                    b.Property(x => x.IsActive).HasColumnName(nameof(OperatorType.IsActive)).IsRequired();
                });
        builder.Entity<PdvType>(b =>
                {
                    b.ToTable(DbTablePrefix + "PdvTypes", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(PdvType.TenantId));
                    b.Property(x => x.Code).HasColumnName(nameof(PdvType.Code)).IsRequired().HasMaxLength(PdvTypeConsts.CodeMaxLength);
                    b.Property(x => x.Label).HasColumnName(nameof(PdvType.Label)).IsRequired().HasMaxLength(PdvTypeConsts.LabelMaxLength);
                    b.Property(x => x.Description).HasColumnName(nameof(PdvType.Description)).IsRequired();
                    b.Property(x => x.IsActive).HasColumnName(nameof(PdvType.IsActive)).IsRequired();
                });

        builder.Entity<TerminalBrand>(b =>
                {
                    b.ToTable(DbTablePrefix + "TerminalBrands", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(TerminalBrand.TenantId));
                    b.Property(x => x.Name).HasColumnName(nameof(TerminalBrand.Name)).IsRequired().HasMaxLength(TerminalBrandConsts.NameMaxLength);
                    b.Property(x => x.Manufacturer).HasColumnName(nameof(TerminalBrand.Manufacturer)).IsRequired().HasMaxLength(TerminalBrandConsts.ManufacturerMaxLength);
                    b.Property(x => x.Country).HasColumnName(nameof(TerminalBrand.Country)).IsRequired().HasMaxLength(TerminalBrandConsts.CountryMaxLength);
                    b.Property(x => x.Website).HasColumnName(nameof(TerminalBrand.Website)).IsRequired().HasMaxLength(TerminalBrandConsts.WebsiteMaxLength);
                    b.Property(x => x.SupportEmail).HasColumnName(nameof(TerminalBrand.SupportEmail)).IsRequired().HasMaxLength(TerminalBrandConsts.SupportEmailMaxLength);
                    b.Property(x => x.SupportPhone).HasColumnName(nameof(TerminalBrand.SupportPhone)).IsRequired().HasMaxLength(TerminalBrandConsts.SupportPhoneMaxLength);
                    b.Property(x => x.IsActive).HasColumnName(nameof(TerminalBrand.IsActive)).IsRequired();
                    b.Property(x => x.CertificationLevel).HasColumnName(nameof(TerminalBrand.CertificationLevel)).IsRequired().HasMaxLength(TerminalBrandConsts.CertificationLevelMaxLength);
                    b.Property(x => x.WarrantyPeriod).HasColumnName(nameof(TerminalBrand.WarrantyPeriod)).IsRequired();
                });
        builder.Entity<TerminalCapacity>(b =>
                {
                    b.ToTable(DbTablePrefix + "TerminalCapacities", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(TerminalCapacity.TenantId));
                    b.Property(x => x.Name).HasColumnName(nameof(TerminalCapacity.Name)).IsRequired().HasMaxLength(TerminalCapacityConsts.NameMaxLength);
                    b.Property(x => x.Description).HasColumnName(nameof(TerminalCapacity.Description)).IsRequired();
                    b.Property(x => x.CapacityType).HasColumnName(nameof(TerminalCapacity.CapacityType)).IsRequired().HasMaxLength(TerminalCapacityConsts.CapacityTypeMaxLength);
                    b.Property(x => x.MaxValue).HasColumnName(nameof(TerminalCapacity.MaxValue)).IsRequired();
                    b.Property(x => x.Unit).HasColumnName(nameof(TerminalCapacity.Unit)).IsRequired().HasMaxLength(TerminalCapacityConsts.UnitMaxLength);
                    b.Property(x => x.MeasurementMethod).HasColumnName(nameof(TerminalCapacity.MeasurementMethod)).IsRequired().HasMaxLength(TerminalCapacityConsts.MeasurementMethodMaxLength);
                    b.Property(x => x.BenchmarkValue).HasColumnName(nameof(TerminalCapacity.BenchmarkValue)).IsRequired();
                    b.Property(x => x.IsActive).HasColumnName(nameof(TerminalCapacity.IsActive)).IsRequired();
                });
        builder.Entity<TerminalModel>(b =>
                {
                    b.ToTable(DbTablePrefix + "TerminalModels", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(TerminalModel.TenantId));
                    b.Property(x => x.TerminalBrandId).HasColumnName(nameof(TerminalModel.TerminalBrandId));
                    b.Property(x => x.ModelName).HasColumnName(nameof(TerminalModel.ModelName)).IsRequired().HasMaxLength(TerminalModelConsts.ModelNameMaxLength);
                    b.Property(x => x.ModelNumber).HasColumnName(nameof(TerminalModel.ModelNumber)).IsRequired().HasMaxLength(TerminalModelConsts.ModelNumberMaxLength);
                    b.Property(x => x.ReleaseDate).HasColumnName(nameof(TerminalModel.ReleaseDate)).IsRequired();
                    b.Property(x => x.EndOfLifeDate).HasColumnName(nameof(TerminalModel.EndOfLifeDate)).IsRequired();
                    b.Property(x => x.Dimensions).HasColumnName(nameof(TerminalModel.Dimensions)).IsRequired().HasMaxLength(TerminalModelConsts.DimensionsMaxLength);
                    b.Property(x => x.Weight).HasColumnName(nameof(TerminalModel.Weight)).IsRequired();
                    b.Property(x => x.DisplaySize).HasColumnName(nameof(TerminalModel.DisplaySize)).IsRequired().HasMaxLength(TerminalModelConsts.DisplaySizeMaxLength);
                    b.Property(x => x.DisplayType).HasColumnName(nameof(TerminalModel.DisplayType)).IsRequired().HasMaxLength(TerminalModelConsts.DisplayTypeMaxLength);
                    b.Property(x => x.KeypadType).HasColumnName(nameof(TerminalModel.KeypadType)).IsRequired().HasMaxLength(TerminalModelConsts.KeypadTypeMaxLength);
                    b.Property(x => x.ConnectivityOptions).HasColumnName(nameof(TerminalModel.ConnectivityOptions)).IsRequired();
                    b.Property(x => x.PowerConsumption).HasColumnName(nameof(TerminalModel.PowerConsumption)).IsRequired();
                    b.Property(x => x.OperatingTemperature).HasColumnName(nameof(TerminalModel.OperatingTemperature)).IsRequired().HasMaxLength(TerminalModelConsts.OperatingTemperatureMaxLength);
                    b.Property(x => x.StorageTemperature).HasColumnName(nameof(TerminalModel.StorageTemperature)).IsRequired().HasMaxLength(TerminalModelConsts.StorageTemperatureMaxLength);
                    b.Property(x => x.Humidity).HasColumnName(nameof(TerminalModel.Humidity)).IsRequired().HasMaxLength(TerminalModelConsts.HumidityMaxLength);
                    b.Property(x => x.Certifications).HasColumnName(nameof(TerminalModel.Certifications)).IsRequired();
                    b.Property(x => x.IsActive).HasColumnName(nameof(TerminalModel.IsActive)).IsRequired();
                });
        builder.Entity<TerminalOperatingSystem>(b =>
                {
                    b.ToTable(DbTablePrefix + "TerminalOperatingSystems", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(TerminalOperatingSystem.TenantId));
                    b.Property(x => x.Name).HasColumnName(nameof(TerminalOperatingSystem.Name)).IsRequired().HasMaxLength(TerminalOperatingSystemConsts.NameMaxLength);
                    b.Property(x => x.Version).HasColumnName(nameof(TerminalOperatingSystem.Version)).IsRequired().HasMaxLength(TerminalOperatingSystemConsts.VersionMaxLength);
                    b.Property(x => x.Vendor).HasColumnName(nameof(TerminalOperatingSystem.Vendor)).IsRequired().HasMaxLength(TerminalOperatingSystemConsts.VendorMaxLength);
                    b.Property(x => x.ReleaseDate).HasColumnName(nameof(TerminalOperatingSystem.ReleaseDate)).IsRequired();
                    b.Property(x => x.SupportEndDate).HasColumnName(nameof(TerminalOperatingSystem.SupportEndDate)).IsRequired();
                    b.Property(x => x.Architecture).HasColumnName(nameof(TerminalOperatingSystem.Architecture)).IsRequired().HasMaxLength(TerminalOperatingSystemConsts.ArchitectureMaxLength);
                    b.Property(x => x.MinimumRam).HasColumnName(nameof(TerminalOperatingSystem.MinimumRam)).IsRequired();
                    b.Property(x => x.MinimumStorage).HasColumnName(nameof(TerminalOperatingSystem.MinimumStorage)).IsRequired();
                    b.Property(x => x.SecurityLevel).HasColumnName(nameof(TerminalOperatingSystem.SecurityLevel)).IsRequired().HasMaxLength(TerminalOperatingSystemConsts.SecurityLevelMaxLength);
                    b.Property(x => x.UpdateFrequency).HasColumnName(nameof(TerminalOperatingSystem.UpdateFrequency)).IsRequired().HasMaxLength(TerminalOperatingSystemConsts.UpdateFrequencyMaxLength);
                    b.Property(x => x.IsActive).HasColumnName(nameof(TerminalOperatingSystem.IsActive)).IsRequired();
                    b.Property(x => x.LicenseType).HasColumnName(nameof(TerminalOperatingSystem.LicenseType)).IsRequired().HasMaxLength(TerminalOperatingSystemConsts.LicenseTypeMaxLength);
                });
        builder.Entity<TerminalStatus>(b =>
                {
                    b.ToTable(DbTablePrefix + "TerminalStatuses", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(TerminalStatus.TenantId));
                    b.Property(x => x.Code).HasColumnName(nameof(TerminalStatus.Code)).IsRequired().HasMaxLength(TerminalStatusConsts.CodeMaxLength);
                    b.Property(x => x.Label).HasColumnName(nameof(TerminalStatus.Label)).IsRequired().HasMaxLength(TerminalStatusConsts.LabelMaxLength);
                    b.Property(x => x.Description).HasColumnName(nameof(TerminalStatus.Description)).IsRequired();
                    b.Property(x => x.IsActive).HasColumnName(nameof(TerminalStatus.IsActive)).IsRequired();
                });
        builder.Entity<TerminalType>(b =>
                {
                    b.ToTable(DbTablePrefix + "TerminalTypes", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(TerminalType.TenantId));
                    b.Property(x => x.Name).HasColumnName(nameof(TerminalType.Name)).IsRequired().HasMaxLength(TerminalTypeConsts.NameMaxLength);
                    b.Property(x => x.Description).HasColumnName(nameof(TerminalType.Description)).IsRequired();
                    b.Property(x => x.Category).HasColumnName(nameof(TerminalType.Category)).IsRequired().HasMaxLength(TerminalTypeConsts.CategoryMaxLength);
                    b.Property(x => x.SupportedOperations).HasColumnName(nameof(TerminalType.SupportedOperations)).IsRequired();
                    b.Property(x => x.SecurityFeatures).HasColumnName(nameof(TerminalType.SecurityFeatures)).IsRequired();
                    b.Property(x => x.ConnectivityRequirements).HasColumnName(nameof(TerminalType.ConnectivityRequirements)).IsRequired();
                    b.Property(x => x.PowerRequirements).HasColumnName(nameof(TerminalType.PowerRequirements)).IsRequired();
                    b.Property(x => x.EnvironmentalRequirements).HasColumnName(nameof(TerminalType.EnvironmentalRequirements)).IsRequired();
                    b.Property(x => x.ComplianceStandards).HasColumnName(nameof(TerminalType.ComplianceStandards)).IsRequired();
                    b.Property(x => x.IsActive).HasColumnName(nameof(TerminalType.IsActive)).IsRequired();
                });
        builder.Entity<Operator>(b =>
                {
                    b.ToTable(DbTablePrefix + "Operators", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(Operator.TenantId));
                    b.Property(x => x.ActorId).HasColumnName(nameof(Operator.ActorId));
                    b.Property(x => x.ContactEmail).HasColumnName(nameof(Operator.ContactEmail)).IsRequired().HasMaxLength(OperatorConsts.ContactEmailMaxLength);
                    b.Property(x => x.ContactPhone).HasColumnName(nameof(Operator.ContactPhone)).IsRequired().HasMaxLength(OperatorConsts.ContactPhoneMaxLength);
                    b.Property(x => x.OperatorTypeId).HasColumnName(nameof(Operator.OperatorTypeId));
                    b.Property(x => x.GovernmentLicense).HasColumnName(nameof(Operator.GovernmentLicense)).IsRequired().HasMaxLength(OperatorConsts.GovernmentLicenseMaxLength);
                    b.Property(x => x.RegulatoryBody).HasColumnName(nameof(Operator.RegulatoryBody)).IsRequired().HasMaxLength(OperatorConsts.RegulatoryBodyMaxLength);
                    b.Property(x => x.OperatingLicense).HasColumnName(nameof(Operator.OperatingLicense)).IsRequired().HasMaxLength(OperatorConsts.OperatingLicenseMaxLength);
                    b.Property(x => x.LicenseExpiryDate).HasColumnName(nameof(Operator.LicenseExpiryDate)).IsRequired();
                    b.Property(x => x.CompanySize).HasColumnName(nameof(Operator.CompanySize)).IsRequired().HasMaxLength(OperatorConsts.CompanySizeMaxLength);
                    b.Property(x => x.Industry).HasColumnName(nameof(Operator.Industry)).IsRequired().HasMaxLength(OperatorConsts.IndustryMaxLength);
                    b.Property(x => x.Website).HasColumnName(nameof(Operator.Website)).IsRequired().HasMaxLength(OperatorConsts.WebsiteMaxLength);
                    b.Property(x => x.EmployeeCount).HasColumnName(nameof(Operator.EmployeeCount)).IsRequired();
                    b.Property(x => x.ParentCompanyId).HasColumnName(nameof(Operator.ParentCompanyId));

                    // Add MerchantCode property
                    b.Property(x => x.MerchantCode)
                        .HasColumnName(nameof(Operator.MerchantCode))
                        .IsRequired()
                        .HasMaxLength(OperatorConsts.MerchantCodeMaxLength);
                });
        builder.Entity<ActorRelationType>(b =>
                {
                    b.ToTable(DbTablePrefix + "ActorRelationTypes", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(ActorRelationType.TenantId));
                    b.Property(x => x.Code).HasColumnName(nameof(ActorRelationType.Code));
                    b.Property(x => x.Label).HasColumnName(nameof(ActorRelationType.Label)).IsRequired();
                    b.Property(x => x.Description).HasColumnName(nameof(ActorRelationType.Description));
                    b.Property(x => x.IsActive).HasColumnName(nameof(ActorRelationType.IsActive));
                    b.Property(x => x.IsBidirectional).HasColumnName(nameof(ActorRelationType.IsBidirectional));
                });
        builder.Entity<ActorRelation>(b =>
                {
                    b.ToTable(DbTablePrefix + "ActorRelations", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(ActorRelation.TenantId));
                    b.Property(x => x.FromActorId).HasColumnName(nameof(ActorRelation.FromActorId));
                    b.Property(x => x.ToActorId).HasColumnName(nameof(ActorRelation.ToActorId));
                    b.Property(x => x.RelationTypeId).HasColumnName(nameof(ActorRelation.RelationTypeId));
                    b.Property(x => x.IsActive).HasColumnName(nameof(ActorRelation.IsActive));
                    b.Property(x => x.ValidFrom).HasColumnName(nameof(ActorRelation.ValidFrom));
                    b.Property(x => x.ValidUntil).HasColumnName(nameof(ActorRelation.ValidUntil));
                });
        builder.Entity<Biller>(b =>
                {
                    b.ToTable(DbTablePrefix + "Billers", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(Biller.TenantId));
                    b.Property(x => x.ActorId).HasColumnName(nameof(Biller.ActorId));
                    b.Property(x => x.BusinessType).HasColumnName(nameof(Biller.BusinessType)).IsRequired().HasMaxLength(BillerConsts.BusinessTypeMaxLength);
                    b.Property(x => x.VatNumber).HasColumnName(nameof(Biller.VatNumber)).IsRequired().HasMaxLength(BillerConsts.VatNumberMaxLength);
                    b.Property(x => x.BankAccountNumber).HasColumnName(nameof(Biller.BankAccountNumber)).IsRequired().HasMaxLength(BillerConsts.BankAccountNumberMaxLength);
                    b.Property(x => x.BankName).HasColumnName(nameof(Biller.BankName)).IsRequired().HasMaxLength(BillerConsts.BankNameMaxLength);
                    b.Property(x => x.Iban).HasColumnName(nameof(Biller.Iban)).IsRequired().HasMaxLength(BillerConsts.IbanMaxLength);
                    b.Property(x => x.Swift).HasColumnName(nameof(Biller.Swift)).IsRequired().HasMaxLength(BillerConsts.SwiftMaxLength);
                    b.Property(x => x.CreditLimit).HasColumnName(nameof(Biller.CreditLimit)).IsRequired();
                    b.Property(x => x.PaymentTerms).HasColumnName(nameof(Biller.PaymentTerms)).IsRequired();
                    b.Property(x => x.ContractStartDate).HasColumnName(nameof(Biller.ContractStartDate)).IsRequired();
                    b.Property(x => x.ContractEndDate).HasColumnName(nameof(Biller.ContractEndDate)).IsRequired();
                    b.Property(x => x.CommissionRate).HasColumnName(nameof(Biller.CommissionRate)).IsRequired();
                    b.Property(x => x.RiskLevel).HasColumnName(nameof(Biller.RiskLevel)).IsRequired().HasMaxLength(BillerConsts.RiskLevelMaxLength);
                    b.Property(x => x.KycStatus).HasColumnName(nameof(Biller.KycStatus)).IsRequired().HasMaxLength(BillerConsts.KycStatusMaxLength);
                    b.Property(x => x.FatouratiId).HasColumnName(nameof(Biller.FatouratiId)).IsRequired().HasMaxLength(BillerConsts.FatouratiIdMaxLength);
                    b.Property(x => x.ParentActorId).HasColumnName(nameof(Biller.ParentActorId));
                });

        builder.Entity<PointsOfService>(b =>
                {
                    b.ToTable(DbTablePrefix + "PointsOfServices", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(PointsOfService.TenantId));
                    b.Property(x => x.ActorId).HasColumnName(nameof(PointsOfService.ActorId));
                    b.Property(x => x.PdvTypeId).HasColumnName(nameof(PointsOfService.PdvTypeId));
                    b.Property(x => x.OperatingHours).HasColumnName(nameof(PointsOfService.OperatingHours)).IsRequired().HasMaxLength(PointsOfServiceConsts.OperatingHoursMaxLength);
                    b.Property(x => x.Timezone).HasColumnName(nameof(PointsOfService.Timezone)).IsRequired().HasMaxLength(PointsOfServiceConsts.TimezoneMaxLength);
                    b.Property(x => x.MaxDailyLimit).HasColumnName(nameof(PointsOfService.MaxDailyLimit)).IsRequired();
                    b.Property(x => x.MaxMonthlyLimit).HasColumnName(nameof(PointsOfService.MaxMonthlyLimit)).IsRequired();
                    b.Property(x => x.CurrentDailyVolume).HasColumnName(nameof(PointsOfService.CurrentDailyVolume)).IsRequired();
                    b.Property(x => x.CurrentMonthlyVolume).HasColumnName(nameof(PointsOfService.CurrentMonthlyVolume)).IsRequired();
                    b.Property(x => x.Latitude).HasColumnName(nameof(PointsOfService.Latitude)).IsRequired();
                    b.Property(x => x.Longitude).HasColumnName(nameof(PointsOfService.Longitude)).IsRequired();
                    b.Property(x => x.GeofenceRadius).HasColumnName(nameof(PointsOfService.GeofenceRadius)).IsRequired();
                    b.Property(x => x.MaintenanceSchedule).HasColumnName(nameof(PointsOfService.MaintenanceSchedule)).IsRequired().HasMaxLength(PointsOfServiceConsts.MaintenanceScheduleMaxLength);
                    b.Property(x => x.LastMaintenanceDate).HasColumnName(nameof(PointsOfService.LastMaintenanceDate)).IsRequired();
                    b.Property(x => x.NextMaintenanceDate).HasColumnName(nameof(PointsOfService.NextMaintenanceDate)).IsRequired();
                    b.Property(x => x.ParentActorId).HasColumnName(nameof(PointsOfService.ParentActorId));

                    // New fields
                    b.Property(x => x.BillGroupId).HasColumnName(nameof(PointsOfService.BillGroupId));

                    b.Property(x => x.SoftPosMerchantCode)
                        .HasColumnName(nameof(PointsOfService.SoftPosMerchantCode))
                        .HasMaxLength(PointsOfServiceConsts.SoftPosMerchantCodeMaxLength);

                    b.Property(x => x.PrintMode)
                        .HasColumnName(nameof(PointsOfService.PrintMode))
                        .HasConversion<int>()
                        .IsRequired();

                    b.Property(x => x.PrintReceiptTypes)
                        .HasColumnName(nameof(PointsOfService.PrintReceiptTypes));

                    b.Property(x => x.AccessTokenTtlMinutes)
                        .HasColumnName(nameof(PointsOfService.AccessTokenTtlMinutes));
                    b.Property(x => x.RefreshTokenTtlMinutes)
                        .HasColumnName(nameof(PointsOfService.RefreshTokenTtlMinutes));
                });

        builder.Entity<Bill>(b =>
                {
                    b.ToTable(DbTablePrefix + "Bills", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(Bill.TenantId));
                    b.Property(x => x.BillerId).HasColumnName(nameof(Bill.BillerId));
                    b.Property(x => x.Reference).HasColumnName(nameof(Bill.Reference)).IsRequired();
                    b.Property(x => x.ExternalReference).HasColumnName(nameof(Bill.ExternalReference)).IsRequired();
                    b.Property(x => x.Name).HasColumnName(nameof(Bill.Name)).IsRequired();
                    b.Property(x => x.Description).HasColumnName(nameof(Bill.Description));
                    b.Property(x => x.Category).HasColumnName(nameof(Bill.Category));
                    b.Property(x => x.Currency).HasColumnName(nameof(Bill.Currency));
                    b.Property(x => x.Priority).HasColumnName(nameof(Bill.Priority));
                    b.Property(x => x.Status).HasColumnName(nameof(Bill.Status));
                    b.Property(x => x.FtouratiId).HasColumnName(nameof(Bill.FtouratiId));
                    b.Property(x => x.SyncDate).HasColumnName(nameof(Bill.SyncDate));
                    b.Property(x => x.IsActive).HasColumnName(nameof(Bill.IsActive));
                    b.Property(x => x.Notes).HasColumnName(nameof(Bill.Notes));
                });
        builder.Entity<BillGroup>(b =>
                {
                    b.ToTable(DbTablePrefix + "BillGroups", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(BillGroup.TenantId));
                    b.Property(x => x.Code).HasColumnName(nameof(BillGroup.Code)).IsRequired();
                    b.Property(x => x.BillId).HasColumnName(nameof(BillGroup.BillId)).IsRequired(); ;
                    b.Property(x => x.BillCode).HasColumnName(nameof(BillGroup.BillCode));
                    b.Property(x => x.BillerCode).HasColumnName(nameof(BillGroup.BillerCode));
                    b.Property(x => x.Name).HasColumnName(nameof(BillGroup.Name));
                    b.Property(x => x.IsActive).HasColumnName(nameof(BillGroup.IsActive));
                });

        builder.Entity<TerminalConfigurationView>(b =>
        {
            b.ToView("vw_terminal_configuration2"); // Your view name

            // CRITICAL: Mark as HasNoKey() since it's a view without a real primary key
            b.HasNoKey();

            // OR if you want to treat terminal_internal_id as a key for querying:
            // b.HasKey(x => x.TerminalInternalId);
            b.Metadata.SetIsTableExcludedFromMigrations(true);

            b.Property(x => x.TerminalInternalId).HasColumnName("terminal_internal_id");
            b.Property(x => x.TerminalExternalId).HasColumnName("terminal_external_id");
            b.Property(x => x.TerminalSerialNumber).HasColumnName("terminal_serial_number");
            b.Property(x => x.TerminalMacAddress).HasColumnName("terminal_mac_address");
            b.Property(x => x.TerminalModel).HasColumnName("terminal_model");
            b.Property(x => x.TerminalFirmwareVersion).HasColumnName("terminal_firmware_version");
            b.Property(x => x.TerminalLastConfigUpdate).HasColumnName("terminal_last_config_update");
            b.Property(x => x.TerminalStatus).HasColumnName("terminal_status");
            b.Property(x => x.TerminalPushModeActive).HasColumnName("terminal_push_mode_active");
            b.Property(x => x.MerchantId).HasColumnName("merchant_id");
            b.Property(x => x.MerchantName).HasColumnName("merchant_name");
            b.Property(x => x.MerchantActorId).HasColumnName("merchant_actor_id");
            b.Property(x => x.PdvId).HasColumnName("pdv_id");
            b.Property(x => x.PdvName).HasColumnName("pdv_name");
            b.Property(x => x.NtfyServerUrl).HasColumnName("ntfy_server_url");
            b.Property(x => x.NtfyTopic).HasColumnName("ntfy_topic");
            b.Property(x => x.PaymentMethodsData).HasColumnName("payment_methods_data");
            b.Property(x => x.CreditorThemeData).HasColumnName("creditor_theme_data");
            b.Property(x => x.SoftPosMerchantCode).HasColumnName("softpos_merchant_code");
            b.Property(x => x.PrintMode).HasColumnName("print_mode").HasConversion<int>();
            b.Property(x => x.PrintReceiptTypes).HasColumnName("print_receipt_types");
            b.Property(x => x.TerminalExtractiveModeActive).HasColumnName("terminal_extractive_mode_active");
            b.Property(x => x.TerminalDeclarativeModeActive).HasColumnName("terminal_declarative_mode_active");
            b.Property(x => x.PaymentModesData).HasColumnName("payment_modes_data");
        });
        builder.Entity<MenuLine>(b =>
                {
                    b.ToTable(DbTablePrefix + "MenuLines", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(MenuLine.TenantId));
                    b.Property(x => x.Name).HasColumnName(nameof(MenuLine.Name)).IsRequired();
                    b.Property(x => x.Code).HasColumnName(nameof(MenuLine.Code)).IsRequired();
                    b.Property(x => x.DisplayName).HasColumnName(nameof(MenuLine.DisplayName)).IsRequired();
                    b.Property(x => x.Icon).HasColumnName(nameof(MenuLine.Icon));
                    b.Property(x => x.Order).HasColumnName(nameof(MenuLine.Order));
                    b.Property(x => x.Route).HasColumnName(nameof(MenuLine.Route));
                    b.Property(x => x.PermissionName).HasColumnName(nameof(MenuLine.PermissionName));
                    b.Property(x => x.IsActive).HasColumnName(nameof(MenuLine.IsActive));
                    b.Property(x => x.IsGroup).HasColumnName(nameof(MenuLine.IsGroup));
                    b.Property(x => x.ParentId).HasColumnName(nameof(MenuLine.ParentId));
                    b.Property(x => x.PaymentModeCode).HasColumnName(nameof(MenuLine.PaymentModeCode)).HasMaxLength(MenuLinePaymentModeCodes.MaxLength);
                });

        builder.Entity<ActorMenuLine>(b =>
                {
                    b.ToTable(DbTablePrefix + "ActorMenuLines", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(ActorMenuLine.TenantId));
                    b.Property(x => x.ActorId).HasColumnName(nameof(ActorMenuLine.ActorId)).IsRequired();
                    b.Property(x => x.MenuLineId).HasColumnName(nameof(ActorMenuLine.MenuLineId)).IsRequired();
                    b.Property(x => x.IsEnabled).HasColumnName(nameof(ActorMenuLine.IsEnabled)).IsRequired();
                    b.Property(x => x.ActorType).HasColumnName(nameof(ActorMenuLine.ActorType)).IsRequired();
                    b.Property(x => x.ActorTypeId).HasColumnName(nameof(ActorMenuLine.ActorTypeId));
                    // Sparse override table: at most one LIVE explicit row per (actor, menu line).
                    // The entity is soft-delete (FullAudited), so the unique index MUST be filtered on
                    // IsDeleted = false — otherwise create -> soft-delete -> re-create the same pair would
                    // hit a 23505 unique violation on the dead row (review A1). Filtered/partial indexes
                    // are supported on PostgreSQL and SQLite (tests); Oracle does not support them here, so
                    // it falls back to a plain unique index and the release cherry-pick must add the
                    // function-based/filtered-unique equivalent for Oracle.
                    var actorMenuLineIndex = b.HasIndex(x => new { x.ActorId, x.MenuLineId }).IsUnique();
                    var providerName = Database.ProviderName ?? string.Empty;
                    if (providerName.Contains("Npgsql"))
                    {
                        actorMenuLineIndex.HasFilter("\"IsDeleted\" = false");
                    }
                    else if (providerName.Contains("Sqlite"))
                    {
                        // SQLite (tests) partial index; bool is stored as 0/1.
                        actorMenuLineIndex.HasFilter("\"IsDeleted\" = 0");
                    }
                    // Oracle: plain unique index; the release cherry-pick adds the function-based equivalent.
                });

        // Read-only, keyless projection over the physical "Terminals" table (owned by POSAuthentication,
        // co-located in the same PostgreSQL database). Excluded from migrations — MerchantConfiguration
        // does NOT own or manage this table. Used only to resolve a terminal's actor hierarchy and for
        // this feature's LOCAL cache invalidation.
        builder.Entity<TerminalHierarchyRef>(b =>
                {
                    b.ToTable(DbTablePrefix + "Terminals", DbSchema);
                    b.HasNoKey();
                    b.Metadata.SetIsTableExcludedFromMigrations(true);
                    b.Property(x => x.Id).HasColumnName(nameof(TerminalHierarchyRef.Id));
                    b.Property(x => x.ActorId).HasColumnName(nameof(TerminalHierarchyRef.ActorId));
                    b.Property(x => x.PdvId).HasColumnName(nameof(TerminalHierarchyRef.PdvId));
                    b.Property(x => x.ParentActorId).HasColumnName(nameof(TerminalHierarchyRef.ParentActorId));
                    // MULTI-MERCHANT (S5.1). Read-only, like every other column here: POSAuthentication's
                    // migration installs it, MerchantConfiguration only queries it.
                    b.Property(x => x.ParentTerminalId).HasColumnName(nameof(TerminalHierarchyRef.ParentTerminalId));
                    b.Property(x => x.IsDeleted).HasColumnName(nameof(TerminalHierarchyRef.IsDeleted));
                });

        builder.Entity<Form>(b =>
                {
                    b.ToTable(DbTablePrefix + "Forms", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(Form.TenantId));
                    b.Property(x => x.Name).HasColumnName(nameof(Form.Name)).IsRequired();
                    b.Property(x => x.Code).HasColumnName(nameof(Form.Code)).IsRequired();
                    b.Property(x => x.Title).HasColumnName(nameof(Form.Title));
                    b.Property(x => x.Description).HasColumnName(nameof(Form.Description));
                    b.Property(x => x.BillId).HasColumnName(nameof(Form.BillId));
                    b.Property(x => x.FormType).HasColumnName(nameof(Form.FormType)).HasConversion<string>();
                    b.Property(x => x.Version).HasColumnName(nameof(Form.Version));
                    b.Property(x => x.IsActive).HasColumnName(nameof(Form.IsActive));
                    b.Property(x => x.Layout).HasColumnName(nameof(Form.Layout)).HasConversion<string>();
                    b.Property(x => x.SubmitButtonText).HasColumnName(nameof(Form.SubmitButtonText));
                    b.Property(x => x.CancelButtonText).HasColumnName(nameof(Form.CancelButtonText));
                    b.Property(x => x.ShowProgressBar).HasColumnName(nameof(Form.ShowProgressBar));
                    b.Property(x => x.SubmissionLimit).HasColumnName(nameof(Form.SubmissionLimit));
                    b.HasMany(x => x.FormLines).WithOne().HasForeignKey(x => x.FormId).IsRequired().OnDelete(DeleteBehavior.Cascade);
                });
        builder.Entity<FormLine>(b =>
                {
                    b.ToTable(DbTablePrefix + "FormLines", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(FormLine.TenantId));
                    b.Property(x => x.Label).HasColumnName(nameof(FormLine.Label)).IsRequired();
                    b.Property(x => x.Name).HasColumnName(nameof(FormLine.Name)).IsRequired();
                    b.Property(x => x.FieldType).HasColumnName(nameof(FormLine.FieldType)).HasConversion<string>();
                    b.Property(x => x.IsRequired).HasColumnName(nameof(FormLine.IsRequired));
                    b.Property(x => x.Placeholder).HasColumnName(nameof(FormLine.Placeholder));
                    b.Property(x => x.Order).HasColumnName(nameof(FormLine.Order));
                    b.Property(x => x.DefaultValue).HasColumnName(nameof(FormLine.DefaultValue));
                    b.Property(x => x.HelpText).HasColumnName(nameof(FormLine.HelpText));
                    b.Property(x => x.IsVisible).HasColumnName(nameof(FormLine.IsVisible));
                    b.Property(x => x.IsActive).HasColumnName(nameof(FormLine.IsActive));
                    b.Property(x => x.Icon).HasColumnName(nameof(FormLine.Icon));
                    b.Property(x => x.IsReadOnly).HasColumnName(nameof(FormLine.IsReadOnly));
                    b.Property(x => x.MaxLength).HasColumnName(nameof(FormLine.MaxLength));
                    b.Property(x => x.MinLength).HasColumnName(nameof(FormLine.MinLength));
                    b.Property(x => x.MaxValue).HasColumnName(nameof(FormLine.MaxValue));
                    b.Property(x => x.MinValue).HasColumnName(nameof(FormLine.MinValue));
                    b.Property(x => x.Step).HasColumnName(nameof(FormLine.Step));
                    b.Property(x => x.Regex).HasColumnName(nameof(FormLine.Regex));
                    b.Property(x => x.OptionsJson).HasColumnName(nameof(FormLine.OptionsJson));
                    b.Property(x => x.OptionsUrl).HasColumnName(nameof(FormLine.OptionsUrl));
                    b.Property(x => x.StorageType).HasColumnName(nameof(FormLine.StorageType)).HasConversion<string>();
                    b.Property(x => x.SystemKey).HasColumnName(nameof(FormLine.SystemKey));
                    b.Property(x => x.IsInfoToShow).HasColumnName(nameof(FormLine.IsInfoToShow));
                    b.HasOne<Form>().WithMany(x => x.FormLines).HasForeignKey(x => x.FormId).IsRequired().OnDelete(DeleteBehavior.Cascade);
                });
        builder.Entity<UserActorAssignment>(b =>
                {
                    b.ToTable(DbTablePrefix + "UserActorAssignments", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(UserActorAssignment.TenantId));
                    b.Property(x => x.UserId).HasColumnName(nameof(UserActorAssignment.UserId));
                    b.Property(x => x.ActorId).HasColumnName(nameof(UserActorAssignment.ActorId));
                    b.Property(x => x.AssignedActorType).HasColumnName(nameof(UserActorAssignment.AssignedActorType));
                    b.Property(x => x.IsActive).HasColumnName(nameof(UserActorAssignment.IsActive));
                    b.Property(x => x.AssignedBy).HasColumnName(nameof(UserActorAssignment.AssignedBy));
                    b.Property(x => x.ExpiresAt).HasColumnName(nameof(UserActorAssignment.ExpiresAt));
                    b.Property(x => x.Reason).HasColumnName(nameof(UserActorAssignment.Reason));
                });
        builder.Entity<ActorPaymentMethod>(b =>
                {
                    b.ToTable(DbTablePrefix + "ActorPaymentMethods", DbSchema);
                    b.ConfigureByConvention();
                    b.Property(x => x.TenantId).HasColumnName(nameof(ActorPaymentMethod.TenantId));
                    b.Property(x => x.ActorId).HasColumnName(nameof(ActorPaymentMethod.ActorId));
                    b.Property(x => x.PaymentMethodId).HasColumnName(nameof(ActorPaymentMethod.PaymentMethodId));
                    b.Property(x => x.IsEnabled).HasColumnName(nameof(ActorPaymentMethod.IsEnabled)).IsRequired();
                    b.Property(x => x.Configuration).HasColumnName(nameof(ActorPaymentMethod.Configuration)).IsRequired();
                    b.Property(x => x.FeesOverride).HasColumnName(nameof(ActorPaymentMethod.FeesOverride)).IsRequired();
                    b.Property(x => x.LimitsOverride).HasColumnName(nameof(ActorPaymentMethod.LimitsOverride)).IsRequired();
                    b.Property(x => x.SupportedFlows).HasColumnName(nameof(ActorPaymentMethod.SupportedFlows));
                });

        builder.Entity<FatouratiSystemKey>(b =>
        {
            b.ToTable(DbTablePrefix + "FatouratiSystemKeys", DbSchema);
            b.ConfigureByConvention();
            b.Property(x => x.TenantId).HasColumnName(nameof(FatouratiSystemKey.TenantId));
            b.Property(x => x.AquereurID).HasColumnName(nameof(FatouratiSystemKey.AquereurID)).IsRequired().HasMaxLength(FatouratiSystemKeyConsts.AquereurIDMaxLength);
            b.Property(x => x.TypeCanal).HasColumnName(nameof(FatouratiSystemKey.TypeCanal)).IsRequired().HasMaxLength(FatouratiSystemKeyConsts.TypeCanalMaxLength);
            b.Property(x => x.ModeID).HasColumnName(nameof(FatouratiSystemKey.ModeID)).IsRequired().HasMaxLength(FatouratiSystemKeyConsts.ModeIDMaxLength);
            b.Property(x => x.Label).HasColumnName(nameof(FatouratiSystemKey.Label)).HasMaxLength(FatouratiSystemKeyConsts.LabelMaxLength);
            b.Property(x => x.EncryptedSecretKey).HasColumnName(nameof(FatouratiSystemKey.EncryptedSecretKey)).IsRequired().HasMaxLength(FatouratiSystemKeyConsts.EncryptedSecretKeyMaxLength);
            b.Property(x => x.IsActive).HasColumnName(nameof(FatouratiSystemKey.IsActive)).IsRequired();
            b.HasIndex(x => new { x.TenantId, x.AquereurID, x.TypeCanal, x.ModeID }).IsUnique();
        });
    }
}