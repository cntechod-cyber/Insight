using FluentAssertions;
using Insight.Infrastructure.Core.Data;
using Insight.Infrastructure.Modules.SystemManagement.Services;
using Insight.Models.Enums;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace Insight.Tests.Infrastructure;

[TestFixture]
public class EfAuditOutboxWriterTests
{
    [Test]
    public async Task Should_WritePendingOutboxRecord_When_WriteCalled()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var writer = new EfAuditOutboxWriter(context);

        await writer.WriteAsync("evt", "{\"a\":1}", CancellationToken.None);

        var record = await context.AuditLogOutboxes.SingleAsync();
        record.EventType.Should().Be("evt");
        record.Payload.Should().Be("{\"a\":1}");
        record.Status.Should().Be(OutboxStatus.Pending);
        record.CreatedAtUtc.Should().NotBe(default);
    }

    [Test]
    public void Should_ThrowException_When_DbContextIsNull()
    {
        var action = () => new EfAuditOutboxWriter(null!);
        action.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public async Task Should_ThrowException_When_EventTypeIsInvalid()
    {
        using var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;
        await using var context = new AppDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var writer = new EfAuditOutboxWriter(context);

        var action = async () => await writer.WriteAsync(" ", "{}", CancellationToken.None);

        await action.Should().ThrowAsync<ArgumentException>();
    }
}


