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
public class GetLoginAuditLogsQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnLoginAuditLogs_When_EventsMatch()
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
            OutboxId = 5,
            EventType = "LoginUserCommand.Succeeded",
            Payload = "{\"UserId\":\"u-3\",\"TraceId\":\"trace-3\"}",
            LoggedAtUtc = DateTime.UtcNow.AddMinutes(-2),
            PayloadHash = "hash-5",
            PreviousChainHash = "prev-5",
            ChainHash = "chain-5",
            Signature = "sig-5",
            SignatureAlgorithm = "SHA256",
            CreatedAt = DateTime.UtcNow
        });
        context.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            OutboxId = 6,
            EventType = "CreateRoleCommand.Succeeded",
            Payload = "{}",
            LoggedAtUtc = DateTime.UtcNow.AddMinutes(-1),
            PayloadHash = "hash-6",
            PreviousChainHash = "prev-6",
            ChainHash = "chain-6",
            Signature = "sig-6",
            SignatureAlgorithm = "SHA256",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var handler = new GetLoginAuditLogsQueryHandler(context);

        var result = await handler.HandleAsync(new GetLoginAuditLogsQuery
        {
            Page = 1,
            PageSize = 20,
            EventType = "LoginUserCommand",
            UserId = "u-3",
            TraceId = "trace-3"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Items.Should().ContainSingle(item => item.EventType == "LoginUserCommand.Succeeded");
    }
}


