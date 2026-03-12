using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Insight.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ModelChanges20260312 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "HardwareFingerprint",
                table: "Licenses",
                newName: "ServerHardwareFingerprint");

            migrationBuilder.AddColumn<DateTime>(
                name: "ServerHardwareVerifiedAt",
                table: "Licenses",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ServerHardwareVerifiedAt",
                table: "Licenses");

            migrationBuilder.RenameColumn(
                name: "ServerHardwareFingerprint",
                table: "Licenses",
                newName: "HardwareFingerprint");
        }
    }
}
