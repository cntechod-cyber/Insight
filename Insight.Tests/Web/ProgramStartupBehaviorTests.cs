using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class ProgramStartupBehaviorTests
{
    [Test]
    public void Should_NotCreateSchema_When_AutoMigrationsDisabled_And_NoMigrationsDefined()
    {
        string databasePath = CreateTestDatabasePath();
        try
        {
            using (var factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureAppConfiguration((_, config) =>
                    {
                        config.AddInMemoryCollection(new Dictionary<string, string?>
                        {
                            ["ConnectionStrings:DefaultConnection"] = $"Data Source={databasePath}",
                            ["Authentication:ApiKey"] = "test-api-key-1234",
                            ["Startup:ApplyMigrationsOnStartup"] = "false",
                            ["Startup:FailOnPendingMigrations"] = "false",
                            ["Startup:SkipDataSeedOnStartup"] = "true"
                        });
                    });
                }))
            {
                _ = factory.CreateClient();

                using var connection = new SqliteConnection($"Data Source={databasePath}");
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table';";
                long tableCount = (long)(command.ExecuteScalar() ?? 0L);
                tableCount.Should().Be(0);
            }
        }
        finally
        {
            if (File.Exists(databasePath))
            {
                try
                {
                    File.Delete(databasePath);
                }
                catch (IOException)
                {
                }
            }
        }
    }

    private static string CreateTestDatabasePath()
    {
        return Path.Combine(Path.GetTempPath(), $"insight-startup-{Guid.NewGuid():N}.db");
    }

}
