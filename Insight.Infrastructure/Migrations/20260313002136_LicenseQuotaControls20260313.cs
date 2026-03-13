using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Insight.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LicenseQuotaControls20260313 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaxConcurrentSessions",
                table: "Licenses",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxDailyRequests",
                table: "Licenses",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "LicenseUsageQuotas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    LicenseId = table.Column<int>(type: "INTEGER", nullable: false),
                    PermissionKey = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    PeriodStartUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PeriodSeconds = table.Column<int>(type: "INTEGER", nullable: false),
                    UsedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CreatedBy = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    UpdatedBy = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LicenseUsageQuotas", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LicenseUsageQuotas_LicenseId_PermissionKey_PeriodStartUtc_PeriodSeconds",
                table: "LicenseUsageQuotas",
                columns: new[] { "LicenseId", "PermissionKey", "PeriodStartUtc", "PeriodSeconds" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LicenseUsageQuotas");

            migrationBuilder.DropColumn(
                name: "MaxConcurrentSessions",
                table: "Licenses");

            migrationBuilder.DropColumn(
                name: "MaxDailyRequests",
                table: "Licenses");
        }
    }
}
