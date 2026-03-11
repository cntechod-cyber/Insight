using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Insight.Infrastructure.Migrations;

[DbContext(typeof(Insight.Infrastructure.Data.AppDbContext))]
[Migration("20260311020000_PermissionResourcesAndRoleBindings")]
public partial class PermissionResourcesAndRoleBindings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PermissionResources",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ResourceKey = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                Name = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                DisplayName = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                ResourceType = table.Column<int>(type: "INTEGER", nullable: false),
                Module = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                PermissionName = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                ParentId = table.Column<int>(type: "INTEGER", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                CreatedBy = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                UpdatedBy = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                DeletedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PermissionResources", x => x.Id);
                table.ForeignKey(
                    name: "FK_PermissionResources_PermissionResources_ParentId",
                    column: x => x.ParentId,
                    principalTable: "PermissionResources",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PermissionResources_Module_ResourceType",
            table: "PermissionResources",
            columns: new[] { "Module", "ResourceType" });

        migrationBuilder.CreateIndex(
            name: "IX_PermissionResources_ParentId",
            table: "PermissionResources",
            column: "ParentId");

        migrationBuilder.CreateIndex(
            name: "IX_PermissionResources_ResourceKey",
            table: "PermissionResources",
            column: "ResourceKey",
            unique: true);

        if (ActiveProvider == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            migrationBuilder.Sql("""
                CREATE TABLE RolePermissionBindings_temp (
                    Id INTEGER NOT NULL CONSTRAINT "PK_RolePermissionBindings" PRIMARY KEY AUTOINCREMENT,
                    RoleName TEXT NOT NULL,
                    PermissionName TEXT NOT NULL,
                    ResourceId INTEGER NULL,
                    CreatedAt TEXT NOT NULL,
                    CreatedBy TEXT NOT NULL,
                    UpdatedAt TEXT NULL,
                    UpdatedBy TEXT NULL,
                    IsDeleted INTEGER NOT NULL,
                    DeletedAt TEXT NULL,
                    CONSTRAINT "FK_RolePermissionBindings_PermissionResources_ResourceId"
                        FOREIGN KEY ("ResourceId") REFERENCES "PermissionResources" ("Id")
                        ON DELETE RESTRICT
                );
                """);
            migrationBuilder.Sql("""
                INSERT INTO RolePermissionBindings_temp
                (Id, RoleName, PermissionName, ResourceId, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, IsDeleted, DeletedAt)
                SELECT Id, RoleName, PermissionName, NULL, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, IsDeleted, DeletedAt
                FROM RolePermissionBindings;
                """);
            migrationBuilder.DropTable(
                name: "RolePermissionBindings");
            migrationBuilder.RenameTable(
                name: "RolePermissionBindings_temp",
                newName: "RolePermissionBindings");
            migrationBuilder.CreateIndex(
                name: "IX_RolePermissionBindings_RoleName_PermissionName",
                table: "RolePermissionBindings",
                columns: new[] { "RoleName", "PermissionName" },
                unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_RolePermissionBindings_RoleName_ResourceId",
                table: "RolePermissionBindings",
                columns: new[] { "RoleName", "ResourceId" },
                unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_RolePermissionBindings_ResourceId",
                table: "RolePermissionBindings",
                column: "ResourceId");
        }
        else
        {
            migrationBuilder.AddColumn<int>(
                name: "ResourceId",
                table: "RolePermissionBindings",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissionBindings_RoleName_ResourceId",
                table: "RolePermissionBindings",
                columns: new[] { "RoleName", "ResourceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissionBindings_ResourceId",
                table: "RolePermissionBindings",
                column: "ResourceId");

            migrationBuilder.AddForeignKey(
                name: "FK_RolePermissionBindings_PermissionResources_ResourceId",
                table: "RolePermissionBindings",
                column: "ResourceId",
                principalTable: "PermissionResources",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        if (ActiveProvider == "Microsoft.EntityFrameworkCore.Sqlite")
        {
            migrationBuilder.DropTable(
                name: "PermissionResources");
            migrationBuilder.Sql("""
                CREATE TABLE RolePermissionBindings_temp (
                    Id INTEGER NOT NULL CONSTRAINT "PK_RolePermissionBindings" PRIMARY KEY AUTOINCREMENT,
                    RoleName TEXT NOT NULL,
                    PermissionName TEXT NOT NULL,
                    CreatedAt TEXT NOT NULL,
                    CreatedBy TEXT NOT NULL,
                    UpdatedAt TEXT NULL,
                    UpdatedBy TEXT NULL,
                    IsDeleted INTEGER NOT NULL,
                    DeletedAt TEXT NULL
                );
                """);
            migrationBuilder.Sql("""
                INSERT INTO RolePermissionBindings_temp
                (Id, RoleName, PermissionName, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, IsDeleted, DeletedAt)
                SELECT Id, RoleName, PermissionName, CreatedAt, CreatedBy, UpdatedAt, UpdatedBy, IsDeleted, DeletedAt
                FROM RolePermissionBindings;
                """);
            migrationBuilder.DropTable(
                name: "RolePermissionBindings");
            migrationBuilder.RenameTable(
                name: "RolePermissionBindings_temp",
                newName: "RolePermissionBindings");
            migrationBuilder.CreateIndex(
                name: "IX_RolePermissionBindings_RoleName_PermissionName",
                table: "RolePermissionBindings",
                columns: new[] { "RoleName", "PermissionName" },
                unique: true);
        }
        else
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RolePermissionBindings_PermissionResources_ResourceId",
                table: "RolePermissionBindings");

            migrationBuilder.DropIndex(
                name: "IX_RolePermissionBindings_RoleName_ResourceId",
                table: "RolePermissionBindings");

            migrationBuilder.DropIndex(
                name: "IX_RolePermissionBindings_ResourceId",
                table: "RolePermissionBindings");

            migrationBuilder.DropColumn(
                name: "ResourceId",
                table: "RolePermissionBindings");

            migrationBuilder.DropTable(
                name: "PermissionResources");
        }
    }
}
