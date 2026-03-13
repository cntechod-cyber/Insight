using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Insight.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LicenseEntitlements20260313 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LicensedFeatures",
                table: "Licenses",
                type: "TEXT",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LicensedModules",
                table: "Licenses",
                type: "TEXT",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaxNodes",
                table: "Licenses",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LicensedFeatures",
                table: "Licenses");

            migrationBuilder.DropColumn(
                name: "LicensedModules",
                table: "Licenses");

            migrationBuilder.DropColumn(
                name: "MaxNodes",
                table: "Licenses");
        }
    }
}
