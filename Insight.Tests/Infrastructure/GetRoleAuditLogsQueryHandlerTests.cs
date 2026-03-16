using FluentAssertions;
using Insight.Application.Modules.AuditManagement.Queries;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.UserManagement.Handlers;
using Insight.Models.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class GetRoleAuditLogsQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnRoleAuditLogs_When_EventsMatch()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        context.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            OutboxId = 1,
            EventType = "CreateRoleCommand.Succeeded",
            Payload = "{\"UserId\":\"u-1\",\"TraceId\":\"trace-1\"}",
            LoggedAtUtc = DateTime.UtcNow.AddMinutes(-2),
            PayloadHash = "hash-1",
            PreviousChainHash = "prev-1",
            ChainHash = "chain-1",
            Signature = "sig-1",
            SignatureAlgorithm = "SHA256",
            CreatedAt = DateTime.UtcNow
        });
        context.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            OutboxId = 2,
            EventType = "GrantRolePermissionCommand.Succeeded",
            Payload = "{}",
            LoggedAtUtc = DateTime.UtcNow.AddMinutes(-1),
            PayloadHash = "hash-2",
            PreviousChainHash = "prev-2",
            ChainHash = "chain-2",
            Signature = "sig-2",
            SignatureAlgorithm = "SHA256",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var handler = new GetRoleAuditLogsQueryHandler(context);

        var result = await handler.HandleAsync(new GetRoleAuditLogsQuery
        {
            Page = 1,
            PageSize = 20,
            EventType = "CreateRoleCommand",
            UserId = "u-1",
            TraceId = "trace-1"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Items.Should().ContainSingle(item => item.EventType == "CreateRoleCommand.Succeeded");
    }
}


