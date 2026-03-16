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
public class GetOperationAuditLogsQueryHandlerTests
{
    [Test]
    public async Task Should_ReturnOperationAuditLogs_When_EventsMatch()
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
            OutboxId = 7,
            EventType = "CreateUserCommand.Succeeded",
            Payload = "{\"UserId\":\"u-4\",\"TraceId\":\"trace-4\"}",
            LoggedAtUtc = DateTime.UtcNow.AddMinutes(-2),
            PayloadHash = "hash-7",
            PreviousChainHash = "prev-7",
            ChainHash = "chain-7",
            Signature = "sig-7",
            SignatureAlgorithm = "SHA256",
            CreatedAt = DateTime.UtcNow
        });
        context.SecurityAuditLogs.Add(new SecurityAuditLog
        {
            OutboxId = 8,
            EventType = "LoginUserCommand.Succeeded",
            Payload = "{}",
            LoggedAtUtc = DateTime.UtcNow.AddMinutes(-1),
            PayloadHash = "hash-8",
            PreviousChainHash = "prev-8",
            ChainHash = "chain-8",
            Signature = "sig-8",
            SignatureAlgorithm = "SHA256",
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        var handler = new GetOperationAuditLogsQueryHandler(context);

        var result = await handler.HandleAsync(new GetOperationAuditLogsQuery
        {
            Page = 1,
            PageSize = 20,
            EventType = "CreateUserCommand",
            UserId = "u-4",
            TraceId = "trace-4"
        }, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Items.Should().ContainSingle(item => item.EventType == "CreateUserCommand.Succeeded");
    }
}


