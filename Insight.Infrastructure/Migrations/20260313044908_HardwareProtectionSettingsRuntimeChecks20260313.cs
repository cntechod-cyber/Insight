using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Insight.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class HardwareProtectionSettingsRuntimeChecks20260313 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HardwareProtectionSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 32, nullable: false),
                    HardwareGuardEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    HardwareValidationEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    RuntimeFileIntegrityCheckEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    FailClosedOnCheckError = table.Column<bool>(type: "INTEGER", nullable: false),
                    HardwareBaselineFilePath = table.Column<string>(type: "TEXT", maxLength: 260, nullable: false),
                    AutoInitializeHardwareBaseline = table.Column<bool>(type: "INTEGER", nullable: false),
                    FileIntegrityEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    FailStartupOnIntegrityViolation = table.Column<bool>(type: "INTEGER", nullable: false),
                    FileIntegrityBaselineFilePath = table.Column<string>(type: "TEXT", maxLength: 260, nullable: false),
                    FileIntegrityMaxReportedIssues = table.Column<int>(type: "INTEGER", nullable: false),
                    HardwareWatchdogEnabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    HardwareWatchdogIntervalSeconds = table.Column<int>(type: "INTEGER", nullable: false),
                    HardwareWatchdogMissedHeartbeatThreshold = table.Column<int>(type: "INTEGER", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    UpdatedBy = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HardwareProtectionSettings", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HardwareProtectionSettings_Name",
                table: "HardwareProtectionSettings",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HardwareProtectionSettings");
        }
    }
}
