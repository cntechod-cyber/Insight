using FluentAssertions;
using Insight.Application.Commands;
using Insight.Infrastructure.Data;
using Insight.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Web;

[TestFixture]
public class RecoverSystemCommandHandlerTests
{
    [Test]
    public async Task Should_CreateHardwareProfile_When_TokenIsValid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new RecoverSystemCommandHandler(context);
        var command = new RecoverSystemCommand
        {
            RecoveryToken = "INSIGHT-RECOVER-KEY",
            IdempotencyKey = "recover-1",
            HardwareFingerprint = "hw-test-001"
        };

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        context.HardwareProfiles.Should().ContainSingle(x => x.Fingerprint == "hw-test-001");
    }

    [Test]
    public async Task Should_ReturnFailedResult_When_TokenIsInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var handler = new RecoverSystemCommandHandler(context);
        var command = new RecoverSystemCommand
        {
            RecoveryToken = "invalid-token",
            IdempotencyKey = "recover-2",
            HardwareFingerprint = "hw-test-002"
        };

        var result = await handler.HandleAsync(command, CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.ErrorCode.Should().Be("RECOVERY_TOKEN_INVALID");
    }
}
