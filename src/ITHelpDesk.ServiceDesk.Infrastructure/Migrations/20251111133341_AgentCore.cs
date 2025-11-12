using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITHelpDesk.ServiceDesk.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgentCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "core");

            migrationBuilder.CreateTable(
                name: "AgentPolicy",
                schema: "core",
                columns: table => new
                {
                    AgentPolicyId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: true),
                    HeartbeatIntervalSeconds = table.Column<int>(type: "int", nullable: false, defaultValue: 300),
                    PerformanceIntervalSeconds = table.Column<int>(type: "int", nullable: false, defaultValue: 60),
                    InventoryIntervalMinutes = table.Column<int>(type: "int", nullable: false, defaultValue: 60),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ConfigurationJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgentPolicy", x => x.AgentPolicyId);
                });

            migrationBuilder.CreateTable(
                name: "CleanupLog",
                schema: "ops",
                columns: table => new
                {
                    CleanupLogId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TaskName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    StartedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordsAffected = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Success"),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CleanupLog", x => x.CleanupLogId);
                });

            migrationBuilder.CreateTable(
                name: "Kartlar",
                schema: "core",
                columns: table => new
                {
                    KartId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExternalId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Hostname = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    MachineName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OperatingSystem = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    OsVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Environment = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSeenUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AgentPolicyId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kartlar", x => x.KartId);
                    table.ForeignKey(
                        name: "FK_Kartlar_AgentPolicy_AgentPolicyId",
                        column: x => x.AgentPolicyId,
                        principalSchema: "core",
                        principalTable: "AgentPolicy",
                        principalColumn: "AgentPolicyId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "AgentRuntime",
                schema: "core",
                columns: table => new
                {
                    AgentRuntimeId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgentDeviceId = table.Column<long>(type: "bigint", nullable: false),
                    AgentVersion = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    OperatingUser = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MacAddress = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PolicyVersion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    RegisteredUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastCheckInUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgentRuntime", x => x.AgentRuntimeId);
                    table.ForeignKey(
                        name: "FK_AgentRuntime_Kartlar_AgentDeviceId",
                        column: x => x.AgentDeviceId,
                        principalSchema: "core",
                        principalTable: "Kartlar",
                        principalColumn: "KartId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Alerts",
                schema: "ops",
                columns: table => new
                {
                    AgentAlertId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AgentDeviceId = table.Column<long>(type: "bigint", nullable: false),
                    AlertType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Info"),
                    MetricName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MetricValue = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Threshold = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ResolvedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alerts", x => x.AgentAlertId);
                    table.ForeignKey(
                        name: "FK_Alerts_Kartlar_AgentDeviceId",
                        column: x => x.AgentDeviceId,
                        principalSchema: "core",
                        principalTable: "Kartlar",
                        principalColumn: "KartId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Commands_KartId",
                schema: "ops",
                table: "Commands",
                column: "KartId");

            migrationBuilder.CreateIndex(
                name: "IX_AgentRuntime_AgentDeviceId",
                schema: "core",
                table: "AgentRuntime",
                column: "AgentDeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_Alerts_AgentDeviceId",
                schema: "ops",
                table: "Alerts",
                column: "AgentDeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_Kartlar_AgentPolicyId",
                schema: "core",
                table: "Kartlar",
                column: "AgentPolicyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Commands_Kartlar_KartId",
                schema: "ops",
                table: "Commands",
                column: "KartId",
                principalSchema: "core",
                principalTable: "Kartlar",
                principalColumn: "KartId",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Commands_Kartlar_KartId",
                schema: "ops",
                table: "Commands");

            migrationBuilder.DropTable(
                name: "AgentRuntime",
                schema: "core");

            migrationBuilder.DropTable(
                name: "Alerts",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "CleanupLog",
                schema: "ops");

            migrationBuilder.DropTable(
                name: "Kartlar",
                schema: "core");

            migrationBuilder.DropTable(
                name: "AgentPolicy",
                schema: "core");

            migrationBuilder.DropIndex(
                name: "IX_Commands_KartId",
                schema: "ops",
                table: "Commands");
        }
    }
}
