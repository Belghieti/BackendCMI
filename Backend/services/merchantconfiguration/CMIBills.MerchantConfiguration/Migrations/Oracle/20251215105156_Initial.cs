using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.MerchantConfiguration.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ActorRelations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    FromActorId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ToActorId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    RelationTypeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ValidFrom = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ValidUntil = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActorRelations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActorRelationTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Code = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Label = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsBidirectional = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActorRelationTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Actors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(255)", maxLength: 255, nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ActorTypeId = table.Column<Guid>(type: "RAW(16)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Actors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ActorTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Label = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActorTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Billers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    IsCancelable = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsConfirmable = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsRefundable = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsReversible = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsDeletable = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsAutoConfirmed = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ActorId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BusinessType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    VatNumber = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    BankAccountNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    BankName = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Iban = table.Column<string>(type: "NVARCHAR2(34)", maxLength: 34, nullable: false),
                    Swift = table.Column<string>(type: "NVARCHAR2(11)", maxLength: 11, nullable: false),
                    CreditLimit = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    PaymentTerms = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ContractStartDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ContractEndDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CommissionRate = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    RiskLevel = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    KycStatus = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    FatouratiId = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    ParentActorId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Billers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BillGroups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Code = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    BillId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BillCode = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    BillerCode = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Bills",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    BillerId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    Reference = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ExternalReference = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Category = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Currency = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Priority = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Status = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    FtouratiId = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    SyncDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Notes = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bills", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Forms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Title = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    BillId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    FormType = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Version = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Layout = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    SubmitButtonText = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    CancelButtonText = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    ShowProgressBar = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    SubmissionLimit = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Forms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MenuLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Code = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    DisplayName = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Icon = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Order = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    Route = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    PermissionName = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsGroup = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ParentId = table.Column<int>(type: "NUMBER(10)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MenuLines", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "merchconf_EventInbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    MessageId = table.Column<string>(type: "NVARCHAR2(450)", nullable: false),
                    EventName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: false),
                    EventData = table.Column<byte[]>(type: "RAW(2000)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    Processed = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ProcessedTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_merchconf_EventInbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "merchconf_EventOutbox",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    EventName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: false),
                    EventData = table.Column<byte[]>(type: "RAW(2000)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_merchconf_EventOutbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Operators",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    MerchantCode = table.Column<string>(type: "NVARCHAR2(6)", maxLength: 6, nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ActorId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ContactEmail = table.Column<string>(type: "NVARCHAR2(320)", maxLength: 320, nullable: false),
                    ContactPhone = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    OperatorTypeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    GovernmentLicense = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    RegulatoryBody = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    OperatingLicense = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    LicenseExpiryDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CompanySize = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Industry = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Website = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: false),
                    EmployeeCount = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ParentCompanyId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Operators", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OperatorTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Label = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OperatorTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PdvTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Label = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PdvTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PointsOfServices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    BillGroupId = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    PrintMode = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    PrintReceiptTypes = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    AccessTokenTtlMinutes = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    RefreshTokenTtlMinutes = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ActorId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    PdvTypeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    OperatingHours = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Timezone = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    MaxDailyLimit = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    MaxMonthlyLimit = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    CurrentDailyVolume = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    CurrentMonthlyVolume = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    Latitude = table.Column<double>(type: "BINARY_DOUBLE", nullable: false),
                    Longitude = table.Column<double>(type: "BINARY_DOUBLE", nullable: false),
                    GeofenceRadius = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaintenanceSchedule = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    LastMaintenanceDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    NextMaintenanceDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ParentActorId = table.Column<Guid>(type: "RAW(16)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PointsOfServices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TerminalBrands",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Manufacturer = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    Country = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Website = table.Column<string>(type: "NVARCHAR2(500)", maxLength: 500, nullable: false),
                    SupportEmail = table.Column<string>(type: "NVARCHAR2(320)", maxLength: 320, nullable: false),
                    SupportPhone = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    CertificationLevel = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    WarrantyPeriod = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TerminalBrands", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TerminalCapacities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    CapacityType = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    MaxValue = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    Unit = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    MeasurementMethod = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    BenchmarkValue = table.Column<long>(type: "NUMBER(19)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TerminalCapacities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TerminalModels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TerminalBrandId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ModelName = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    ModelNumber = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    ReleaseDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    EndOfLifeDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    Dimensions = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Weight = table.Column<double>(type: "BINARY_DOUBLE", nullable: false),
                    DisplaySize = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    DisplayType = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    KeypadType = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    ConnectivityOptions = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    PowerConsumption = table.Column<double>(type: "BINARY_DOUBLE", nullable: false),
                    OperatingTemperature = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    StorageTemperature = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    Humidity = table.Column<string>(type: "NVARCHAR2(30)", maxLength: 30, nullable: false),
                    Certifications = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TerminalModels", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TerminalOperatingSystems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Version = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Vendor = table.Column<string>(type: "NVARCHAR2(200)", maxLength: 200, nullable: false),
                    ReleaseDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    SupportEndDate = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    Architecture = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    MinimumRam = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MinimumStorage = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    SecurityLevel = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    UpdateFrequency = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    LicenseType = table.Column<string>(type: "NVARCHAR2(20)", maxLength: 20, nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TerminalOperatingSystems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TerminalStatuses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Code = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    Label = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TerminalStatuses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TerminalTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Name = table.Column<string>(type: "NVARCHAR2(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Category = table.Column<string>(type: "NVARCHAR2(50)", maxLength: 50, nullable: false),
                    SupportedOperations = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    SecurityFeatures = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConnectivityRequirements = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    PowerRequirements = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    EnvironmentalRequirements = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ComplianceStandards = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TerminalTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserActorAssignments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ActorId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    AssignedActorType = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    AssignedBy = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ExpiresAt = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    Reason = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserActorAssignments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FormLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "NUMBER(10)", nullable: false)
                        .Annotation("Oracle:Identity", "START WITH 1 INCREMENT BY 1"),
                    CreationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    CreatorId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    LastModificationTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    LastModifierId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    IsDeleted = table.Column<bool>(type: "NUMBER(1)", nullable: false, defaultValue: false),
                    DeleterId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    DeletionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: true),
                    FormId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    Label = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    Name = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    FieldType = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    IsRequired = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Placeholder = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Order = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    DefaultValue = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    HelpText = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    IsVisible = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    IsActive = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    Icon = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    IsReadOnly = table.Column<bool>(type: "NUMBER(1)", nullable: false),
                    MaxLength = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MinLength = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    MaxValue = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    MinValue = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    Step = table.Column<decimal>(type: "DECIMAL(18, 2)", nullable: false),
                    Regex = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    OptionsJson = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    OptionsUrl = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    StorageType = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    SystemKey = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    IsInfoToShow = table.Column<bool>(type: "NUMBER(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FormLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FormLines_Forms_FormId",
                        column: x => x.FormId,
                        principalTable: "Forms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FormLines_FormId",
                table: "FormLines",
                column: "FormId");

            migrationBuilder.CreateIndex(
                name: "IX_merchconf_EventInbox_MessageId",
                table: "merchconf_EventInbox",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_merchconf_EventInbox_Processed_CreationTime",
                table: "merchconf_EventInbox",
                columns: new[] { "Processed", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_merchconf_EventOutbox_CreationTime",
                table: "merchconf_EventOutbox",
                column: "CreationTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActorRelations");

            migrationBuilder.DropTable(
                name: "ActorRelationTypes");

            migrationBuilder.DropTable(
                name: "Actors");

            migrationBuilder.DropTable(
                name: "ActorTypes");

            migrationBuilder.DropTable(
                name: "Billers");

            migrationBuilder.DropTable(
                name: "BillGroups");

            migrationBuilder.DropTable(
                name: "Bills");

            migrationBuilder.DropTable(
                name: "FormLines");

            migrationBuilder.DropTable(
                name: "MenuLines");

            migrationBuilder.DropTable(
                name: "merchconf_EventInbox");

            migrationBuilder.DropTable(
                name: "merchconf_EventOutbox");

            migrationBuilder.DropTable(
                name: "Operators");

            migrationBuilder.DropTable(
                name: "OperatorTypes");

            migrationBuilder.DropTable(
                name: "PdvTypes");

            migrationBuilder.DropTable(
                name: "PointsOfServices");

            migrationBuilder.DropTable(
                name: "TerminalBrands");

            migrationBuilder.DropTable(
                name: "TerminalCapacities");

            migrationBuilder.DropTable(
                name: "TerminalModels");

            migrationBuilder.DropTable(
                name: "TerminalOperatingSystems");

            migrationBuilder.DropTable(
                name: "TerminalStatuses");

            migrationBuilder.DropTable(
                name: "TerminalTypes");

            migrationBuilder.DropTable(
                name: "UserActorAssignments");

            migrationBuilder.DropTable(
                name: "Forms");
        }
    }
}
