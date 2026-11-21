using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMIBills.AuditLoggingService.Migrations.Oracle
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AbpAuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ApplicationName = table.Column<string>(type: "NVARCHAR2(96)", maxLength: 96, nullable: true),
                    UserId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    UserName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    TenantName = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    ImpersonatorUserId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ImpersonatorUserName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    ImpersonatorTenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ImpersonatorTenantName = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    ExecutionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ExecutionDuration = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ClientIpAddress = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    ClientName = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: true),
                    ClientId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    CorrelationId = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: true),
                    BrowserInfo = table.Column<string>(type: "NVARCHAR2(512)", maxLength: 512, nullable: true),
                    HttpMethod = table.Column<string>(type: "NVARCHAR2(16)", maxLength: 16, nullable: true),
                    Url = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    Exceptions = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true),
                    Comments = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    HttpStatusCode = table.Column<int>(type: "NUMBER(10)", nullable: true),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "NVARCHAR2(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AbpAuditLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "audit_EventInbox",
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
                    table.PrimaryKey("PK_audit_EventInbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "audit_EventOutbox",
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
                    table.PrimaryKey("PK_audit_EventOutbox", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AbpAuditLogActions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    AuditLogId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    ServiceName = table.Column<string>(type: "NVARCHAR2(256)", maxLength: 256, nullable: true),
                    MethodName = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: true),
                    Parameters = table.Column<string>(type: "NVARCHAR2(2000)", maxLength: 2000, nullable: true),
                    ExecutionTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ExecutionDuration = table.Column<int>(type: "NUMBER(10)", nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AbpAuditLogActions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AbpAuditLogActions_AbpAuditLogs_AuditLogId",
                        column: x => x.AuditLogId,
                        principalTable: "AbpAuditLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AbpEntityChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    AuditLogId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    ChangeTime = table.Column<DateTime>(type: "TIMESTAMP(7)", nullable: false),
                    ChangeType = table.Column<byte>(type: "NUMBER(3)", nullable: false),
                    EntityTenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    EntityId = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: true),
                    EntityTypeFullName = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    ExtraProperties = table.Column<string>(type: "NVARCHAR2(2000)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AbpEntityChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AbpEntityChanges_AbpAuditLogs_AuditLogId",
                        column: x => x.AuditLogId,
                        principalTable: "AbpAuditLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AbpEntityPropertyChanges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    TenantId = table.Column<Guid>(type: "RAW(16)", nullable: true),
                    EntityChangeId = table.Column<Guid>(type: "RAW(16)", nullable: false),
                    NewValue = table.Column<string>(type: "NVARCHAR2(512)", maxLength: 512, nullable: true),
                    OriginalValue = table.Column<string>(type: "NVARCHAR2(512)", maxLength: 512, nullable: true),
                    PropertyName = table.Column<string>(type: "NVARCHAR2(128)", maxLength: 128, nullable: false),
                    PropertyTypeFullName = table.Column<string>(type: "NVARCHAR2(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AbpEntityPropertyChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AbpEntityPropertyChanges_AbpEntityChanges_EntityChangeId",
                        column: x => x.EntityChangeId,
                        principalTable: "AbpEntityChanges",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AbpAuditLogActions_AuditLogId",
                table: "AbpAuditLogActions",
                column: "AuditLogId");

            migrationBuilder.CreateIndex(
                name: "IX_AbpAuditLogActions_TenantId_ServiceName_MethodName_ExecutionTime",
                table: "AbpAuditLogActions",
                columns: new[] { "TenantId", "ServiceName", "MethodName", "ExecutionTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AbpAuditLogs_TenantId_ExecutionTime",
                table: "AbpAuditLogs",
                columns: new[] { "TenantId", "ExecutionTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AbpAuditLogs_TenantId_UserId_ExecutionTime",
                table: "AbpAuditLogs",
                columns: new[] { "TenantId", "UserId", "ExecutionTime" });

            migrationBuilder.CreateIndex(
                name: "IX_AbpEntityChanges_AuditLogId",
                table: "AbpEntityChanges",
                column: "AuditLogId");

            migrationBuilder.CreateIndex(
                name: "IX_AbpEntityChanges_TenantId_EntityTypeFullName_EntityId",
                table: "AbpEntityChanges",
                columns: new[] { "TenantId", "EntityTypeFullName", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_AbpEntityPropertyChanges_EntityChangeId",
                table: "AbpEntityPropertyChanges",
                column: "EntityChangeId");

            migrationBuilder.CreateIndex(
                name: "IX_audit_EventInbox_MessageId",
                table: "audit_EventInbox",
                column: "MessageId");

            migrationBuilder.CreateIndex(
                name: "IX_audit_EventInbox_Processed_CreationTime",
                table: "audit_EventInbox",
                columns: new[] { "Processed", "CreationTime" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_EventOutbox_CreationTime",
                table: "audit_EventOutbox",
                column: "CreationTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AbpAuditLogActions");

            migrationBuilder.DropTable(
                name: "AbpEntityPropertyChanges");

            migrationBuilder.DropTable(
                name: "audit_EventInbox");

            migrationBuilder.DropTable(
                name: "audit_EventOutbox");

            migrationBuilder.DropTable(
                name: "AbpEntityChanges");

            migrationBuilder.DropTable(
                name: "AbpAuditLogs");
        }
    }
}
