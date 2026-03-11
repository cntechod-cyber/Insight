using FluentAssertions;
using Insight.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class MigrationRollbackTests
{
    [Test]
    public async Task Should_MigrateAndRollback_PermissionResourcesAndRoleBindings()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .ConfigureWarnings(warnings => warnings.Ignore(RelationalEventId.PendingModelChangesWarning))
            .Options;
        await using var context = new AppDbContext(options);

        await context.Database.MigrateAsync();

        (await context.Database.GetAppliedMigrationsAsync())
            .Should()
            .Contain("20260311020000_PermissionResourcesAndRoleBindings");
        (await TableExistsAsync(context, "PermissionResources")).Should().BeTrue();
        (await ColumnExistsAsync(context, "RolePermissionBindings", "ResourceId")).Should().BeTrue();

        var migrator = context.Database.GetService<IMigrator>();
        Func<Task> rollback = () => migrator.MigrateAsync("20260309090000_RoleDefinitions");
        await rollback.Should().ThrowAsync<NotSupportedException>()
            .WithMessage("*DropColumnOperation*");

        (await context.Database.GetAppliedMigrationsAsync())
            .Should()
            .Contain("20260311020000_PermissionResourcesAndRoleBindings");
        (await TableExistsAsync(context, "PermissionResources")).Should().BeTrue();
        (await ColumnExistsAsync(context, "RolePermissionBindings", "ResourceId")).Should().BeTrue();
    }

    private static async Task<bool> TableExistsAsync(AppDbContext context, string tableName)
    {
        using var command = context.Database.GetDbConnection().CreateCommand();
        var parameter = command.CreateParameter();
        parameter.ParameterName = "$name";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);
        command.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name=$name;";
        object? result = await command.ExecuteScalarAsync();
        return result != null && result != DBNull.Value;
    }

    private static async Task<bool> ColumnExistsAsync(AppDbContext context, string tableName, string columnName)
    {
        using var command = context.Database.GetDbConnection().CreateCommand();
        command.CommandText = $"PRAGMA table_info('{tableName}');";
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            string? name = reader["name"]?.ToString();
            if (string.Equals(name, columnName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
