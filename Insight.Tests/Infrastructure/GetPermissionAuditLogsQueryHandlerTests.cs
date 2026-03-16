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
public class GetPermissionAuditLogsQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnPermissionAuditLogs_When_EventsMatch()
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
            OutboxId = 3,
            EventType = "GrantRolePermissionCommand.Succeeded",
            Payload = "{\"UserId\":\"u-2\",\"TraceId\":\"trace-2\"}",
            LoggedAtUtc = DateTime.UtcNow.AddMinutes(-2),
            PayloadHash = "hash-3",
            PreviousChainHash = "prev-3",
            ChainHash = "chain-3",
            Signature = "sig-3",
            SignatureAlgorithm = "SHA256",
            CreatedAt = DateTime.UtcNow
        });
        context.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            OutboxId = 4,
            EventType = "CreateRoleCommand.Succeeded",
            Payload = "{}",
            LoggedAtUtc = DateTime.UtcNow.AddMinutes(-1),
            PayloadHash = "hash-4",
            PreviousChainHash = "prev-4",
            ChainHash = "chain-4",
            Signature = "sig-4",
            SignatureAlgorithm = "SHA256",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var handler = new GetPermissionAuditLogsQueryHandler(context);

        var result = await handler.HandleAsync(new GetPermissionAuditLogsQuery
        {
            Page = 1,
            PageSize = 20,
            EventType = "GrantRolePermissionCommand",
            UserId = "u-2",
            TraceId = "trace-2"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Items.Should().ContainSingle(item => item.EventType == "GrantRolePermissionCommand.Succeeded");
    }
}


